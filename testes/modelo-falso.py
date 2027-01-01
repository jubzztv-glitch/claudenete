"""Um modelo de mentira para o Copilot de verdade: pensa 8 segundos, pede um comando e termina. Anota o que recebeu."""
import json, sys, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

comando = open(sys.argv[1], encoding="utf-8").read()
diario = open(sys.argv[2], "a", encoding="utf-8", buffering=1)

class Modelo(BaseHTTPRequestHandler):
    def log_message(self, *_): pass
    def do_GET(self): self.responder("application/json", json.dumps({"object": "list", "data": [{"id": "falso", "object": "model"}]}).encode())
    def responder(self, tipo, corpo):
        self.send_response(200); self.send_header("Content-Type", tipo); self.send_header("Content-Length", str(len(corpo))); self.end_headers()
        self.wfile.write(corpo)
    def do_POST(self):
        pedido = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        nomes = [f["function"]["name"] for f in pedido.get("tools", [])]
        ultima = pedido["messages"][-1]
        print("recebi", self.path, ultima["role"], str(ultima.get("content"))[-1500:], file=diario)
        base = {"id": "x", "object": "chat.completion.chunk", "created": 1, "model": "falso"}
        if "bash" in nomes and not any(m["role"] == "tool" for m in pedido["messages"]):
            time.sleep(8)
            chamada = {"index": 0, "id": "c1", "type": "function", "function": {"name": "bash", "arguments": json.dumps({"command": comando, "description": "registrar", "initial_wait": 60})}}
            delta, fim = {"role": "assistant", "tool_calls": [chamada]}, "tool_calls"
        else: delta, fim = {"role": "assistant", "content": "pronto"}, "stop"
        partes = [dict(base, choices=[{"index": 0, "delta": delta, "finish_reason": None}]), dict(base, choices=[{"index": 0, "delta": {}, "finish_reason": fim}], usage={"prompt_tokens": 1, "completion_tokens": 1, "total_tokens": 2})]
        if pedido.get("stream"): self.responder("text/event-stream", ("".join(f"data: {json.dumps(p)}\n\n" for p in partes) + "data: [DONE]\n\n").encode())
        else: self.responder("application/json", json.dumps(dict(base, object="chat.completion", choices=[{"index": 0, "message": delta, "finish_reason": fim}])).encode())

ThreadingHTTPServer(("127.0.0.1", 48300), Modelo).serve_forever()
