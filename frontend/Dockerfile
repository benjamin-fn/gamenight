# --- Build stage: Node is only needed to create the static files ---
FROM node:24-alpine AS build
WORKDIR /app

# Dependencies first, so they are cached until the lock file changes. "npm ci" installs exactly what the
# lock file says, while "npm install" could pick newer versions.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

# --- Runtime stage: plain files and a small web server, without Node ---
FROM nginx:1.29-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
