FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
ARG VITE_API_URL=http://localhost:5081
ARG VITE_RADAR_REMOTE_ENTRY=http://localhost:5001/remoteEntry.js
ENV VITE_API_URL=${VITE_API_URL} \
    VITE_RADAR_REMOTE_ENTRY=${VITE_RADAR_REMOTE_ENTRY}
RUN npx vite build

FROM nginx:1.27-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
