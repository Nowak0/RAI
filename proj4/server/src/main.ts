import { buildApp } from "./app.ts";
import { loadAppConfig } from "./config/app-config.ts";

const config = loadAppConfig(process.env);
const app = await buildApp(config);

for (const signal of ["SIGINT", "SIGTERM"] as const) {
  process.once(signal, () => {
    app.log.info(`Otrzymano ${signal}, zamykam serwer`);
    void app.close();
  });
}

await app.listen({ port: config.port, host: "0.0.0.0" });
app.log.info(
  `Pula wątków: ${config.workerPoolSize}, katalog książek: ${config.booksDirectory}, dokumentacja: http://localhost:${config.port}/docs`,
);
