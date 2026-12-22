# Front-end de RanchoVa! — compila con Vite y se sirve con Nginx
FROM node:22-alpine AS compilacion
WORKDIR /app
COPY package*.json ./
RUN npm ci || npm install
COPY . .
# Vacío = la API está en el mismo dominio (Nginx deriva /api al back-end)
ARG VITE_API_URL=
ENV VITE_API_URL=$VITE_API_URL
RUN npm run build

FROM nginx:1.27-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=compilacion /app/dist /usr/share/nginx/html
EXPOSE 80
