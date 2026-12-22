package main

import (
	"bytes"
	"crypto/rand"
	"embed"
	"encoding/json"
	"fmt"
	"io"
	"math"
	"net"
	"net/http"
	"net/url"
	"os"
	"os/exec"
	"os/signal"
	"path/filepath"
	"runtime"
	"sort"
	"strings"
	"sync"
	"syscall"
	"time"
)

//go:embed assets/*
var assets embed.FS

type M = map[string]any
type Request struct {
	Action, ID, Data, Check string
	Tun, System             bool
	Config                  M
}
type Engine struct {
	cmd           *exec.Cmd
	done          chan struct{}
	id            string
	port, metrics int
	since         int64
}

var root, store string
var mu sync.Mutex
var active *Engine
var probes = make(chan bool, 2)

func addr(port int) string { return fmt.Sprintf("127.0.0.1:%d", port) }
func free() int {
	l, e := net.Listen("tcp", addr(0))
	if e != nil {
		panic(e)
	}
	defer l.Close()
	return l.Addr().(*net.TCPAddr).Port
}
func (p *Engine) stop() {
	if p != nil {
		p.cmd.Process.Signal(os.Interrupt)
		select {
		case <-p.done:
		case <-time.After(4 * time.Second):
			p.cmd.Process.Kill()
			<-p.done
		}
	}
}
func (p *Engine) alive() bool {
	if p == nil {
		return false
	}
	select {
	case <-p.done:
		return false
	default:
		return true
	}
}
func start(q Request, tmp bool) (*Engine, error) {
	if q.Config == nil {
		return nil, fmt.Errorf("Xray required")
	}
	port := 10808
	if tmp {
		port = free()
	}
	for _, n := range []int{port, 10809} {
		if tmp && n == 10809 {
			continue
		}
		probe, e := net.Listen("tcp", addr(n))
		if e != nil {
			return nil, e
		}
		probe.Close()
	}
	metrics := free()
	in := []M{{"listen": "127.0.0.1", "protocol": "http", "port": port, "sniffing": M{"enabled": true, "destOverride": []string{"http", "tls"}, "routeOnly": true}}}
	if !tmp {
		in = append(in, M{"listen": "127.0.0.1", "protocol": "socks", "port": 10809, "settings": M{"udp": true}})
	}
	if !tmp && q.Tun {
		settings := M{"name": "utun12", "mtu": 1400, "gateway": []string{"10.77.0.1/30", "fd77:abcd::1/126"}, "autoSystemRoutingTable": []string{"0.0.0.0/0", "::/0"}, "autoOutboundsInterface": "auto"}
		if runtime.GOOS == "linux" {
			settings["name"] = "a2box12"
			settings["autoSystemDnsToGateway"] = true
		}
		in = append(in, M{"protocol": "tun", "settings": settings, "sniffing": M{"enabled": true, "destOverride": []string{"http", "tls", "quic"}, "routeOnly": true}})
	}
	cfg := M{"log": M{"loglevel": "none"}, "inbounds": in, "outbounds": q.Config["outbounds"], "metrics": M{"listen": addr(metrics)}, "stats": M{}, "policy": M{"system": M{"statsOutboundUplink": true, "statsOutboundDownlink": true}}}
	if !tmp {
		cfg["routing"] = q.Config["routing"]
	}
	b, _ := json.Marshal(cfg)
	binary := "xray"
	if runtime.GOOS == "windows" {
		binary = "xray.exe"
	}
	cmd := exec.Command(filepath.Join(root, binary), "run", "-format", "json", "-c", "stdin:")
	cmd.Dir = root
	cmd.Stdin = bytes.NewReader(b)
	if e := cmd.Start(); e != nil {
		return nil, e
	}
	p := &Engine{cmd, make(chan struct{}), q.ID, port, metrics, time.Now().UnixMilli()}
	go func() { cmd.Wait(); close(p.done) }()
	for i := 0; i < 90; i++ {
		time.Sleep(60 * time.Millisecond)
		if !p.alive() {
			break
		}
		c, e := net.DialTimeout("tcp", addr(port), 120*time.Millisecond)
		if e == nil {
			c.Close()
			return p, nil
		}
	}
	p.stop()
	return nil, fmt.Errorf("Xray startup failed")
}
func client(p *Engine, timeout int) *http.Client {
	tr := &http.Transport{DisableCompression: true}
	if p != nil {
		tr.Proxy = http.ProxyURL(&url.URL{Scheme: "http", Host: addr(p.port)})
	}
	return &http.Client{Transport: tr, Timeout: time.Duration(timeout) * time.Second, CheckRedirect: func(*http.Request, []*http.Request) error { return http.ErrUseLastResponse }}
}
func get(c *http.Client, u string) ([]byte, int, string) {
	r, e := c.Get(u)
	if e != nil {
		return nil, 0, ""
	}
	defer r.Body.Close()
	b, e := io.ReadAll(io.LimitReader(r.Body, 5<<20))
	if e != nil {
		return nil, 0, ""
	}
	return b, r.StatusCode, r.Header.Get("Subscription-Userinfo")
}
func ping(p *Engine, key string) string {
	c := client(p, 7)
	defer c.CloseIdleConnections()
	targets := [][2]string{{"Google", "https://www.google.com/generate_204"}, {"Microsoft", "http://www.msftconnecttest.com/connecttest.txt"}, {"Gstatic", "https://www.gstatic.com/generate_204"}, {"Cloudflare", "https://www.cloudflare.com/cdn-cgi/trace"}, {"HTTP", "http://connectivitycheck.gstatic.com/generate_204"}}
	sort.SliceStable(targets, func(i, j int) bool { return targets[i][0] == key && targets[j][0] != key })
	for _, target := range targets {
		best := int64(0)
		for i := 0; i < 2; i++ {
			t := time.Now()
			b, code, _ := get(c, target[1])
			ms := max(int64(1), time.Since(t).Milliseconds())
			if code != 204 && !(code == 200 && (strings.TrimSpace(string(b)) == "Microsoft Connect Test" || target[0] == "Cloudflare" && bytes.Contains(b, []byte("ip=")))) {
				break
			}
			if best == 0 || ms < best {
				best = ms
			}
		}
		if best > 0 {
			return fmt.Sprint(best, " ms")
		}
	}
	return "No response"
}
func speed(p *Engine) M {
	c := client(p, 60)
	defer c.CloseIdleConnections()
	var rates []float64
	var ping []float64
	var jitter float64
	payload := make([]byte, 1000000)
	rand.Read(payload)
	for i := -1; i < 11; i++ {
		t := time.Now()
		n := 1
		if i >= 5 {
			n = 3000000
		}
		if i >= 8 {
			n = len(payload)
			r, e := c.Post("https://speed.cloudflare.com/__up", "application/octet-stream", bytes.NewReader(payload))
			if e != nil {
				return nil
			}
			io.Copy(io.Discard, r.Body)
			r.Body.Close()
			if r.StatusCode/100 != 2 {
				return nil
			}
		} else {
			b, code, _ := get(c, fmt.Sprintf("https://speed.cloudflare.com/__down?bytes=%d&r=%d", n, t.UnixNano()))
			if code != 200 || len(b) != n {
				return nil
			}
		}
		dt := time.Since(t).Seconds()
		if i < 0 {
			continue
		}
		if i < 5 {
			if i > 0 {
				jitter += math.Abs(ping[i-1]-dt*1000) / 4
			}
			ping = append(ping, dt*1000)
		} else {
			rates = append(rates, float64(n)*8e-6/dt)
		}
	}
	sort.Float64s(ping)
	return M{"rates": rates, "ping": ping[2], "jitter": jitter}
}
func api(q Request) any {
	mu.Lock()
	if !active.alive() {
		revert()
		active = nil
	}
	p := active
	mu.Unlock()
	switch q.Action {
	case "load":
		b, _ := os.ReadFile(store)
		if !json.Valid(b) {
			return "{}"
		}
		return string(b)
	case "save":
		mu.Lock()
		defer mu.Unlock()
		if json.Valid([]byte(q.Data)) && os.WriteFile(store+".tmp", []byte(q.Data), 0600) == nil {
			return os.Rename(store+".tmp", store) == nil
		}
		return false
	case "state":
		if p == nil {
			return M{"id": ""}
		}
		c := client(nil, 1)
		defer c.CloseIdleConnections()
		b, _, _ := get(c, "http://"+addr(p.metrics)+"/debug/vars")
		var x struct {
			Stats struct {
				Outbound struct {
					Proxy struct{ Uplink, Downlink int64 }
				}
			}
		}
		json.Unmarshal(b, &x)
		return M{"id": p.id, "since": p.since, "up": x.Stats.Outbound.Proxy.Uplink, "down": x.Stats.Outbound.Proxy.Downlink}
	case "connect":
		mu.Lock()
		defer mu.Unlock()
		if active != nil {
			return false
		}
		var e error
		active, e = start(q, false)
		if e == nil && q.System && !q.Tun && !enableProxy() {
			revert()
			active.stop()
			active = nil
			return false
		}
		return e == nil
	case "stop":
		mu.Lock()
		defer mu.Unlock()
		revert()
		active.stop()
		active = nil
		return true
	case "ping", "test":
		probes <- true
		defer func() { <-probes }()
		tmp, e := start(q, true)
		if e != nil {
			return nil
		}
		defer tmp.stop()
		if q.Action == "ping" {
			return ping(tmp, q.Check)
		}
		return speed(tmp)
	case "speed":
		return speed(p)
	case "ip":
		if q.Data == "exit" && p == nil {
			return nil
		}
		c := client(p, 9)
		defer c.CloseIdleConnections()
		b, status, _ := get(c, "https://ipwho.is/")
		if status == 200 && json.Valid(b) {
			return string(b)
		}
	case "feed":
		if !strings.HasPrefix(q.Data, "https://") {
			return nil
		}
		c := client(p, 20)
		defer c.CloseIdleConnections()
		b, status, meta := get(c, q.Data)
		if status == 200 {
			return M{"body": string(b), "meta": meta}
		}
	}
	return nil
}
func main() {
	exe, _ := os.Executable()
	root = filepath.Dir(exe)
	dir, e := os.UserConfigDir()
	if e != nil {
		panic(e)
	}
	dir = filepath.Join(dir, "A2Box")
	if e = os.MkdirAll(dir, 0700); e != nil {
		panic(e)
	}
	store = filepath.Join(dir, "profiles.json")
	l, e := net.Listen("tcp", addr(0))
	if e != nil {
		panic(e)
	}
	host := l.Addr().String()
	base := "http://" + host
	key := make([]byte, 32)
	rand.Read(key)
	prefix := fmt.Sprintf("/%x/", key)
	done := make(chan os.Signal, 1)
	signal.Notify(done, os.Interrupt, syscall.SIGTERM)
	server := &http.Server{ReadHeaderTimeout: 5 * time.Second, Handler: http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Referrer-Policy", "no-referrer")
		w.Header().Set("Cache-Control", "no-store")
		w.Header().Set("X-Frame-Options", "DENY")
		w.Header().Set("Content-Security-Policy", "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'; base-uri 'none'")
		if r.Host != host || !strings.HasPrefix(r.URL.Path, prefix) {
			http.NotFound(w, r)
			return
		}
		name := strings.TrimPrefix(r.URL.Path, prefix)
		if name == "api" {
			if r.Method != "POST" || r.Header.Get("Origin") != base || r.Header.Get("X-A2") != "1" {
				http.Error(w, "Forbidden", 403)
				return
			}
			var q Request
			if json.NewDecoder(http.MaxBytesReader(w, r.Body, 16<<20)).Decode(&q) != nil {
				http.Error(w, "Request", 400)
				return
			}
			w.Header().Set("Content-Type", "application/json")
			if q.Action == "quit" {
				w.Write([]byte("true"))
				go func() { time.Sleep(time.Second); done <- os.Interrupt }()
				return
			}
			json.NewEncoder(w).Encode(api(q))
			return
		}
		if name == "" {
			name = "index.html"
		}
		b, e := assets.ReadFile("assets/" + name)
		if e != nil {
			http.NotFound(w, r)
			return
		}
		http.ServeContent(w, r, name, time.Time{}, bytes.NewReader(b))
	})}
	go server.Serve(l)
	opener := "xdg-open"
	if runtime.GOOS == "darwin" {
		opener = "open"
	}
	if exec.Command(opener, base+prefix).Run() != nil {
		fmt.Println(base + prefix)
	}
	<-done
	server.Close()
	mu.Lock()
	revert()
	active.stop()
	mu.Unlock()
}
