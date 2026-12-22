package main

import (
	"context"
	"os/exec"
	"runtime"
	"strconv"
	"strings"
	"time"
)

var restore func()

func revert() {
	if restore != nil {
		restore()
		restore = nil
	}
}
func command(name string, args ...string) (string, bool) {
	ctx, cancel := context.WithTimeout(context.Background(), 6*time.Second)
	defer cancel()
	b, e := exec.CommandContext(ctx, name, args...).Output()
	return strings.TrimSpace(string(b)), e == nil
}
func enableProxy() bool {
	if runtime.GOOS == "linux" {
		const schema = "org.gnome.system.proxy"
		get := func(group, k string) string { v, _ := command("gsettings", "get", schema+group, k); return v }
		set := func(group, k, v string) bool { _, ok := command("gsettings", "set", schema+group, k, v); return ok }
		if get("", "mode") != "'none'" {
			return false
		}
		old := map[string]string{}
		for _, g := range []string{".http", ".https"} {
			for _, k := range []string{"host", "port"} {
				v := get(g, k)
				if v == "" {
					return false
				}
				old[g+k] = v
			}
		}
		restore = func() {
			if get("", "mode") == "'manual'" && get(".http", "host") == "'127.0.0.1'" && get(".http", "port") == "10808" {
				set("", "mode", "'none'")
			}
			for _, g := range []string{".http", ".https"} {
				if get(g, "host") == "'127.0.0.1'" {
					set(g, "host", old[g+"host"])
				}
				if get(g, "port") == "10808" {
					set(g, "port", old[g+"port"])
				}
			}
		}
		for _, g := range []string{".http", ".https"} {
			if !set(g, "host", "'127.0.0.1'") || !set(g, "port", "10808") {
				revert()
				return false
			}
		}
		if !set("", "mode", "'manual'") {
			revert()
			return false
		}
		return true
	}
	if runtime.GOOS != "darwin" {
		return false
	}
	route, ok := command("/sbin/route", "-n", "get", "default")
	if !ok {
		return false
	}
	dev := ""
	for _, line := range strings.Split(route, "\n") {
		if strings.HasPrefix(strings.TrimSpace(line), "interface:") {
			dev = strings.TrimSpace(strings.SplitN(line, ":", 2)[1])
		}
	}
	if dev == "" {
		return false
	}
	network := func(args ...string) (string, bool) { return command("/usr/sbin/networksetup", args...) }
	services, _ := network("-listnetworkserviceorder")
	lines := strings.Split(services, "\n")
	name := ""
	for i, line := range lines {
		if i > 0 && strings.Contains(line, "Device: "+dev+")") {
			_, name, _ = strings.Cut(lines[i-1], ") ")
			break
		}
	}
	if name == "" || strings.HasPrefix(name, "-") {
		return false
	}
	for _, k := range []string{"autoproxyurl", "proxyautodiscovery"} {
		v, ok := network("-get"+k, name)
		if !ok || strings.Contains(v, "Yes") || strings.Contains(v, "On") {
			return false
		}
	}
	kinds := []string{"webproxy", "securewebproxy"}
	type pair struct{ host, port string }
	old := map[string]pair{}
	for _, k := range kinds {
		v, ok := network("-get"+k, name)
		if !ok || !strings.Contains(v, "Enabled: No") || strings.Contains(v, "Authenticated Proxy Enabled: 1") {
			return false
		}
		var p pair
		for _, l := range strings.Split(v, "\n") {
			if strings.HasPrefix(l, "Server:") {
				p.host = strings.TrimSpace(l[7:])
			}
			if strings.HasPrefix(l, "Port:") {
				p.port = strings.TrimSpace(l[5:])
			}
		}
		if p.host != "" {
			if _, e := strconv.Atoi(p.port); e != nil || strings.HasPrefix(p.host, "-") {
				return false
			}
		}
		old[k] = p
	}
	restore = func() {
		for _, k := range kinds {
			v, _ := network("-get"+k, name)
			if strings.Contains(v, "Server: 127.0.0.1\n") && strings.Contains(v, "Port: 10808") {
				if old[k].host != "" {
					network("-set"+k, name, old[k].host, old[k].port)
				}
				network("-set"+k+"state", name, "off")
			}
		}
	}
	for _, k := range kinds {
		if _, ok := network("-set"+k, name, "127.0.0.1", "10808"); !ok {
			revert()
			return false
		}
	}
	return true
}
