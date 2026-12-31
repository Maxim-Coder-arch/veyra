FROM nginx:1.28-alpine
ENV NGINX_ENVSUBST_FILTER=^TRUSTED_PROXY_CIDR$ TRUSTED_PROXY_CIDR=127.0.0.1/32
COPY default.conf.template /etc/nginx/templates/default.conf.template
EXPOSE 8080
