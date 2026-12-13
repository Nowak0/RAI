import type { FastifyPluginCallbackZod } from "fastify-type-provider-zod";
import type { WebSocketBroadcaster } from "./websocket-broadcaster.ts";

export function webSocketRoutes(broadcaster: WebSocketBroadcaster): FastifyPluginCallbackZod {
  return (app, _options, done) => {
    app.get("/ws", { websocket: true, schema: { hide: true } }, (socket, request) => {
      broadcaster.connect(socket);
      request.log.info(`WebSocket: nowy klient (połączonych: ${broadcaster.clientCount})`);
    });
    done();
  };
}
