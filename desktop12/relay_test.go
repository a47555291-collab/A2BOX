package main

import (
	"io"
	"net"
	"net/http"
	"net/http/httptest"
	"os"
	"strings"
	"testing"
	"time"
)

func TestRelay(t *testing.T) {
	root = os.Getenv("BOX_ROOT")
	s := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) { io.WriteString(w, "a2-local") }))
	defer s.Close()
	p, e := start(Request{Config: M{"outbounds": []M{{"protocol": "freedom", "tag": "proxy"}}}}, true)
	if e != nil {
		t.Fatal(e)
	}
	defer p.stop()
	b, code, _ := get(client(p, 4), s.URL)
	if code != 200 || string(b) != "a2-local" {
		t.Fatal(code, string(b))
	}
	t.Log("Loopback proxy + temporary core OK")
}
func TestNoFalsePositive(t *testing.T) {
	root = os.Getenv("BOX_ROOT")
	l, e := net.Listen("tcp", "127.0.0.1:0")
	if e != nil {
		t.Fatal(e)
	}
	defer l.Close()
	go func() {
		for {
			c, e := l.Accept()
			if e != nil {
				return
			}
			c.Close()
		}
	}()
	p, e := start(Request{Config: M{"outbounds": []M{{"protocol": "http", "tag": "proxy", "settings": M{"servers": []M{{"address": "127.0.0.1", "port": l.Addr().(*net.TCPAddr).Port}}}}}}}, true)
	if e != nil {
		t.Fatal(e)
	}
	defer p.stop()
	startTime := time.Now()
	if strings.Contains(ping(p, "Microsoft"), " ms") {
		t.Fatal("accepted a dead upstream")
	}
	t.Log(time.Since(startTime))
}
