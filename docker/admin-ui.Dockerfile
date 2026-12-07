# Build stage: biên dịch AdminUI (Angular) thành static bundle.
FROM node:20-alpine AS build
WORKDIR /app

# Cài dependency trước để tận dụng layer cache; node_modules được cài trong image linux
# (node_modules của host đã bị loại qua .dockerignore).
COPY src/AdminUI/package.json src/AdminUI/package-lock.json ./
RUN npm ci

COPY src/AdminUI/ ./
RUN npm run build

# Runtime stage: nginx phục vụ static SPA + proxy /api, /health sang service `api`.
FROM nginx:alpine AS final
COPY docker/admin-ui.nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/admin-ui/browser /usr/share/nginx/html

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
