# ── Стадия 1: сборка Vue ────────────────────────────────────
FROM node:22-alpine AS build
WORKDIR /app

# Сначала только манифесты: слой с зависимостями кэшируется отдельно
COPY package.json package-lock.json ./
RUN npm ci

# Остальной код и сборка (type-check + vite build)
COPY . .
RUN npm run build

# ── Стадия 2: раздача статики через Nginx ───────────────────
FROM nginx:1.27-alpine AS runtime

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80
