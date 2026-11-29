# Build stage
FROM node:20-alpine AS builder

WORKDIR /app

COPY package*.json ./
# Reused until package*.json changes. The cache mount keeps downloaded packages between
# local builds, so a changed lockfile reinstalls faster (needs BuildKit, the default).
RUN --mount=type=cache,target=/root/.npm npm ci

COPY . .
RUN npm run build

# Production stage — unprivileged nginx: runs as a non-root user and listens on 8080.
FROM nginxinc/nginx-unprivileged:1.27-alpine AS production

COPY --from=builder /app/build /usr/share/nginx/html
# The official entrypoint renders /etc/nginx/templates/*.template (substituting API_UPSTREAM) into conf.d.
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY nginx/security-headers.inc /etc/nginx/conf.d/security-headers.inc

ENV API_UPSTREAM=http://api:8080

EXPOSE 8080
