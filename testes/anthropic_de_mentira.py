"""Faz o papel da API para o Claude Code nos testes: demora 3 segundos, começa a responder e não termina, para dar tempo de interromper.

    python3 testes/anthropic_de_mentira.py <porta>
"""
import json, sys, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer


class Api(BaseHTTPRequestHandler):
    def do_POST(self):
        corpo = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        if not self.path.startswith("/v1/messages") or "count_tokens" in self.path:
            return self.responder({"input_tokens": 1})
        pedido = json.loads(corpo)
        ficha = {"id": "msg_teste", "type": "message", "role": "assistant", "model": pedido["model"], "content": [], "stop_reason": None,
                 "stop_sequence": None, "usage": {"input_tokens": 1, "output_tokens": 1}}
        if not pedido.get("stream"):
            return self.responder({**ficha, "content": [{"type": "text", "text": "oi"}], "stop_reason": "end_turn"})
        self.send_response(200)
        self.send_header("Content-Type", "text/event-stream")
        self.end_headers()
        self.evento("message_start", message=ficha)
        time.sleep(3)
        try:
            self.evento("content_block_start", index=0, content_block={"type": "text", "text": ""})
            for _ in range(240):
                self.evento("content_block_delta", index=0, delta={"type": "text_delta", "text": "pensando... "})
                time.sleep(0.5)
        except OSError:
            pass  # interrompeu

    def do_GET(self):
        self.responder({})

    def evento(self, tipo, **dados):
        self.wfile.write(f"event: {tipo}\ndata: {json.dumps(dict(dados, type=tipo))}\n\n".encode())
        self.wfile.flush()

    def responder(self, dados):
        texto = json.dumps(dados).encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(texto)))
        self.end_headers()
        self.wfile.write(texto)

    def log_message(self, *_):
        pass


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Api).serve_forever()
