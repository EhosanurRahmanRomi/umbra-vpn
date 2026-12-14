using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Umbra {
    // Only data for a client tunnel is imported. Never run a provider-supplied
    // configuration verbatim. The Windows process and management layer are ours.
    internal static class Policy {
        static HashSet<string> Words(string list){return new HashSet<string>(list.Split(' '),StringComparer.Ordinal);}
        static readonly HashSet<string> Blocks=Words("ca cert key tls-crypt tls-crypt-v2 tls-auth extra-certs auth-user-pass");
        static readonly HashSet<string> Keep=Words(
            "proto port rport cipher data-ciphers data-ciphers-fallback auth auth-retry remote-cert-ku remote-cert-eku "+
            "verify-x509-name tls-version-min tls-version-max tls-cipher tls-ciphersuites key-direction keysize "+
            "tun-mtu tun-mtu-extra link-mtu mssfix fragment explicit-exit-notify remote-random remote-random-hostname "+
            "ping ping-restart ping-exit ping-timer-rem keepalive reneg-sec reneg-pkts reneg-bytes hand-window "+
            "topology sndbuf rcvbuf fast-io socket-flags push-peer-info peer-fingerprint connect-timeout "+
            "tls-timeout tls-exit replay-window allow-compression");
        static readonly HashSet<string> Replace=Words(
            "client tls-client pull nobind persist-key persist-tun persist-remote-ip auth-nocache auth-token-user "+
            "verb mute mute-replay-warnings resolv-retry connect-retry connect-retry-max server-poll-timeout "+
            "redirect-gateway redirect-private block-outside-dns register-dns block-ipv6 tun-ipv6 "+
            "route-delay route-method disable-dco windows-driver inactive http-proxy-retry "+
            "ignore-unknown-option opt-verify float remote-cert-tls ns-cert-type dev-type");
        static Notice Invalid(){return new Notice("The server returned an incomplete or incompatible OpenVPN profile.");}
        public static string Build(string data,string[] dns) {
            if(String.IsNullOrWhiteSpace(data) || data.Length>450000 || data.Contains("\0"))throw Invalid();
            var output=new StringBuilder("client\ndev tun\nnobind\npersist-key\npersist-tun\nremote-cert-tls server\n");
            var blocks=new HashSet<string>();
            string block=null; int remotes=0; bool auth=false,modern=false; string legacy=null;
            var savedDns=new List<string>();
            foreach(string raw in data.TrimStart('\uFEFF').Replace("\r\n","\n").Split('\n')) {
                if(raw.Length>240 || raw.Any(c=>c<' ' && c!='\t'))throw Invalid();
                string s=raw.Trim();
                if(block!=null) {
                    if(s=="</"+block+">") {output.AppendLine(s);block=null;continue;}
                    if(s.Contains("<") || s.Contains(">"))throw Invalid();
                    output.AppendLine(raw);continue;
                }
                if(s.Length==0 || s.StartsWith("#") || s.StartsWith(";"))continue;
                if(s.StartsWith("<")) {
                    block=s.Trim('<','>');
                    if(!Blocks.Contains(block) || s!="<"+block+">" || !blocks.Add(block))throw Invalid();
                    output.AppendLine(s);continue;
                }
                s=Regex.Replace(s,@"\s+[;#].*$","").Trim();
                if(s.StartsWith("--"))s=s.Substring(2);
                if(!Regex.IsMatch(s,@"\A[a-z][a-z0-9-]*(?:[ \t]+[a-zA-Z0-9:@=,_./+ !?*'\-""\t]+)?\z"))throw Invalid();
                string[] f=Regex.Split(s,@"[ \t]+");string k=f[0];
                if(k=="ncp-ciphers" || k=="data-ciphers"){
                    if(f.Length!=2 || !Regex.IsMatch(f[1],@"\A[?a-zA-Z0-9_:\-]+\z"))throw Invalid();
                    if(k=="ncp-ciphers"){legacy=f[1];continue;}
                    modern=true;
                }
                if(Replace.Contains(k))continue;
                if(k=="dev" && f.Length==2 && f[1].StartsWith("tun"))continue;
                if(k=="setenv" && f.Length>=2 && (f[1]=="opt" || f[1].StartsWith("IV_") || f[1].StartsWith("UV_")))continue;
                if(k=="auth-user-pass" && f.Length==1) {auth=true;continue;}
                if(k=="dhcp-option" && f.Length==3 && (f[1]=="DNS" || f[1]=="DNS6")) {
                    if(dns.Length==0)savedDns.Add(Assets.ValidateAddress(f[2]));continue;
                }
                if(k=="remote") {
                    if(f.Length<2 || f.Length>4 || !Regex.IsMatch(f[1],@"\A[a-zA-Z0-9][a-zA-Z0-9.:\-]*\z"))throw Invalid();
                    int port;
                    if(f.Length>=3 && (!Int32.TryParse(f[2],out port)|| port<1 || port>65535))throw Invalid();
                    if(++remotes>12)throw Invalid();
                } else if(!Keep.Contains(k) || (k=="allow-compression" && s!="allow-compression no")) {
                    throw new Notice("Unsupported OpenVPN setting: "+k.Substring(0,Math.Min(k.Length,35))+". Connection stopped.");
                }
                output.AppendLine(s);
            }
            if(!modern && legacy!=null)output.AppendLine("data-ciphers "+legacy);
            if(block!=null || !blocks.Contains("ca") || remotes==0)throw Invalid();
            if(auth && !blocks.Contains("auth-user-pass"))throw new Notice("This location requires separate OpenVPN credentials. Select a different server.");
            output.AppendLine("script-security 1\nverb 3\nresolv-retry 10\nconnect-retry 2 8\nconnect-retry-max 3\nserver-poll-timeout 15");
            output.AppendLine("pull-filter ignore \"redirect-gateway\"\npull-filter ignore \"redirect-private\"\nblock-outside-dns");
            output.AppendLine("redirect-gateway def1 ipv6");
            // IPv4-only policies redirect global IPv6 to the TUN interface and
            // reject it there. An explicit IPv6 resolver needs server IPv6 support.
            if(!dns.Any() || dns.Any(s=>!s.Contains(":"))) {
                output.AppendLine("pull-filter ignore \"ifconfig-ipv6\"\npull-filter ignore \"route-ipv6\"\nifconfig-ipv6 fd15:53b6:dea1::2/64 fd15:53b6:dea1::1\nblock-ipv6\ndisable-dco");
                dns=dns.Where(s=>!s.Contains(":")).ToArray();
            }
            if(dns.Length>0)output.AppendLine("pull-filter ignore \"dhcp-option DNS\"\npull-filter ignore \"dns \"");
            foreach(string resolver in dns.Length==0?savedDns.ToArray():dns)output.AppendLine("dhcp-option DNS "+Assets.ValidateAddress(resolver));
            return output.ToString();
        }
    }
}
