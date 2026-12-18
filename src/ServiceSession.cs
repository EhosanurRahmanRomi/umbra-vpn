using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;

namespace Umbra {
    // The desktop and profile parser stay under the ordinary user token. A
    // consented helper holds only the SCM service lifecycle for this session.
    internal sealed class ServiceSession : IDisposable {
        const string ServiceName = "OpenVPNServiceInteractive";
        const string EventPrefix = @"Local\UmbraServiceSession-";
        const int InvalidArguments = 2, StartupFailed = 3, CleanupFailed = 4;
        static readonly TimeSpan ServiceTimeout = TimeSpan.FromSeconds(15);

        Process helper;
        EventWaitHandle stopEvent;
        bool disposed;

        private ServiceSession() {}

        internal static ServiceSession Acquire(CancellationToken cancel) {
            cancel.ThrowIfCancellationRequested();
            using(var service = new ServiceController(ServiceName)) {
                try {
                    if(service.Status == ServiceControllerStatus.Running)
                        return new ServiceSession();
                } catch(InvalidOperationException) {
                    throw new Notice("OpenVPN Interactive Service is missing. Repair the OpenVPN Community installation.");
                }
            }

            var session = new ServiceSession();
            var id = Guid.NewGuid().ToString("N");
            string name = EventPrefix + id;
            bool created;
            using(var ready = new EventWaitHandle(false, EventResetMode.ManualReset, name + "-ready", out created)) {
                if(!created) throw new Notice("Umbra could not reserve the service session.");
                try {
                    session.stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset, name + "-stop", out created);
                    if(!created) throw new Notice("Umbra could not reserve the service session.");
                    using(var parent = Process.GetCurrentProcess()) {
                        string args = "--service-session " + parent.Id.ToString(CultureInfo.InvariantCulture) + " "
                            + parent.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture) + " " + id;
                        using(cancel.Register(() => session.stopEvent.Set())) {
                            cancel.ThrowIfCancellationRequested();
                            try {
                                session.helper = Process.Start(new ProcessStartInfo {
                                    FileName = Assembly.GetExecutingAssembly().Location,
                                    Arguments = args,
                                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
                                    UseShellExecute = true,
                                    Verb = "runas",
                                    WindowStyle = ProcessWindowStyle.Hidden
                                });
                            } catch(Win32Exception ex) {
                                if(ex.NativeErrorCode == 1223)
                                    throw new Notice("Administrator approval was canceled. Connect again and approve Windows to start the VPN service.");
                                throw new Notice("Windows could not launch the OpenVPN service helper.");
                            }
                            if(session.helper == null) throw new Notice("Windows could not launch the OpenVPN service helper.");
                            var timer = Stopwatch.StartNew();
                            while(!ready.WaitOne(100)) {
                                cancel.ThrowIfCancellationRequested();
                                if(session.helper.HasExited)
                                    throw new Notice("The OpenVPN service could not start. Repair the installation or check Windows Services.");
                                if(timer.Elapsed > TimeSpan.FromSeconds(35))
                                    throw new Notice("OpenVPN's service helper did not become ready.");
                            }
                            cancel.ThrowIfCancellationRequested();
                            if(session.helper.HasExited)
                                throw new Notice("OpenVPN's service helper exited unexpectedly.");
                            return session;
                        }
                    }
                } catch {
                    session.Dispose();
                    throw;
                }
            }
        }

        public void Dispose() {
            if(disposed) return;
            disposed = true;
            try {
                if(stopEvent != null) stopEvent.Set();
                if(helper != null) {
                    if(!helper.WaitForExit(38000))
                        throw new Notice("The OpenVPN service is still shutting down. Check Windows Services.");
                    if(helper.ExitCode == CleanupFailed)
                        throw new Notice("Windows could not stop OpenVPN Interactive Service. Check Windows Services.");
                }
            } finally {
                if(helper != null) helper.Dispose();
                if(stopEvent != null) stopEvent.Dispose();
            }
        }

        internal static int RunHelper(string[] args) {
            int parentId;
            long parentTicks;
            Guid token;
            if(args.Length != 4 || !Int32.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out parentId) ||
               parentId <= 0 || !Int64.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out parentTicks) ||
               !Guid.TryParseExact(args[3], "N", out token))
                return InvalidArguments;
            using(var identity = WindowsIdentity.GetCurrent())
                if(!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return InvalidArguments;

            try {
                string name = EventPrefix + token.ToString("N");
                using(var parent = Process.GetProcessById(parentId))
                using(var ready = EventWaitHandle.OpenExisting(name + "-ready"))
                using(var stop = EventWaitHandle.OpenExisting(name + "-stop"))
                using(var current = Process.GetCurrentProcess()) {
                    if(parent.HasExited || parent.SessionId != current.SessionId ||
                       parent.StartTime.ToUniversalTime().Ticks != parentTicks ||
                       !String.Equals(parent.MainModule.FileName, Assembly.GetExecutingAssembly().Location, StringComparison.OrdinalIgnoreCase) ||
                       stop.WaitOne(0))
                        return InvalidArguments;

                    // Serialize concurrent Umbra helpers without changing the
                    // service control permissions of ordinary Windows users.
                    bool owns;
                    using(var guard = new Mutex(true, @"Local\UmbraOpenVPNServiceOwner", out owns)) {
                        if(!owns) return StartupFailed;
                        try { return HoldService(parent, ready, stop); }
                        finally { guard.ReleaseMutex(); }
                    }
                }
            } catch {
                return StartupFailed;
            }
        }

        static int HoldService(Process parent, EventWaitHandle ready, EventWaitHandle stop) {
            bool startedHere = false;
            int result = 0;
            using(var service = new ServiceController(ServiceName)) {
                try {
                    if(service.Status == ServiceControllerStatus.StopPending) {
                        service.WaitForStatus(ServiceControllerStatus.Stopped, ServiceTimeout);
                        service.Refresh();
                    }
                    if(parent.HasExited || stop.WaitOne(0)) return 0;
                    if(service.Status == ServiceControllerStatus.Stopped) {
                        EnableManualIfDisabled();
                        service.Start();
                        startedHere = true;
                        service.WaitForStatus(ServiceControllerStatus.Running, ServiceTimeout);
                    } else if(service.Status == ServiceControllerStatus.StartPending) {
                        service.WaitForStatus(ServiceControllerStatus.Running, ServiceTimeout);
                    }
                    service.Refresh();
                    if(service.Status != ServiceControllerStatus.Running) return StartupFailed;
                    if(!parent.HasExited && !stop.WaitOne(0)) {
                        ready.Set();
                        while(!parent.HasExited && !stop.WaitOne(500)) { }
                    }
                } catch {
                    result = StartupFailed;
                } finally {
                    if(startedHere) {
                        try {
                            service.Refresh();
                            if(service.Status == ServiceControllerStatus.StartPending) {
                                service.WaitForStatus(ServiceControllerStatus.Running, ServiceTimeout);
                                service.Refresh();
                            }
                            if(service.Status != ServiceControllerStatus.Stopped) {
                                if(service.Status != ServiceControllerStatus.StopPending) service.Stop();
                                service.WaitForStatus(ServiceControllerStatus.Stopped, ServiceTimeout);
                            }
                        } catch {
                            result = CleanupFailed;
                        }
                    }
                }
            }
            return result;
        }

        // SCM changes exactly one installed service. All path, account, ACL,
        // dependency and recovery settings remain the vendor's defaults.
        static void EnableManualIfDisabled() {
            using(var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Services\" + ServiceName)) {
                if(key == null) throw new InvalidOperationException("OpenVPN service missing.");
                if(Convert.ToInt32(key.GetValue("Start", 3), CultureInfo.InvariantCulture) != 4) return;
            }
            IntPtr manager = OpenSCManager(null, null, 1);
            if(manager == IntPtr.Zero) throw new Win32Exception();
            try {
                IntPtr service = OpenService(manager, ServiceName, 2);
                if(service == IntPtr.Zero) throw new Win32Exception();
                try {
                    const uint unchanged = 0xffffffff;
                    if(!ChangeServiceConfig(service, unchanged, 3, unchanged, null, null, IntPtr.Zero,
                        null, null, null, null))
                        throw new Win32Exception();
                } finally { CloseServiceHandle(service); }
            } finally { CloseServiceHandle(manager); }
        }

        [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern IntPtr OpenSCManager(string machineName, string databaseName, uint access);
        [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern IntPtr OpenService(IntPtr manager, string name, uint access);
        [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool ChangeServiceConfig(IntPtr service, uint type, uint start, uint error,
            string path, string group, IntPtr tag, string dependencies, string account, string password, string displayName);
        [DllImport("advapi32.dll", SetLastError=true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool CloseServiceHandle(IntPtr handle);
    }
}
