import { createServer } from 'node:http';
import { createConnection } from 'node:net';
import { WebSocketServer, createWebSocketStream } from 'ws';

const port = Number(process.env.CANICA_WS_PORT ?? 8080);
const relayPort = Number(process.env.CANICA_TCP_PORT ?? 7780);
const server = createServer((request, response) => {
    response.writeHead(404).end();
});
const gateway = new WebSocketServer({
    server, path: '/canica', maxPayload: 65540, perMessageDeflate: false,
    verifyClient: ({ req }) => !req.headers.origin && gateway.clients.size < 512
});

gateway.on('connection', socket => {
    const stream = createWebSocketStream(socket);
    const relay = createConnection({ host: '127.0.0.1', port: relayPort });
    relay.setNoDelay(true);
    const close = () => {
        relay.destroy();
        stream.destroy();
    };
    socket.on('message', (_, binary) => { if (!binary) close(); });
    socket.once('close', close);
    stream.once('error', close);
    relay.once('error', error => {
        console.error('Relay TCP:', error.code);
        close();
    });
    relay.once('close', close);
    stream.pipe(relay).pipe(stream);
});

const alive = new WeakSet();
gateway.on('connection', socket => {
    alive.add(socket);
    socket.on('pong', () => alive.add(socket));
});
const heartbeat = setInterval(() => {
    for (const socket of gateway.clients) {
        if (!alive.delete(socket)) socket.terminate();
        else socket.ping();
    }
}, 25000);
heartbeat.unref();

server.listen(port, '127.0.0.1', () => console.log('Canica WS listening on loopback:', port));
