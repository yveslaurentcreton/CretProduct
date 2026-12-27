# syntax=docker/dockerfile:1

# The image is built for linux/amd64 and linux/arm64, in two variants:
#
#   docker build --tag cretproduct .                              without Codex
#   docker build --tag cretproduct:codex --target with-codex .    with Codex

# Keep the Node.js version equal to src/CretProduct.Web/.nvmrc.
FROM --platform=$BUILDPLATFORM node:24.22.0-trixie-slim@sha256:a6155384446670e9719bdc4fd0ebe4d4b29fb32a8d6aa523da3547a6cfbcf22c AS web
WORKDIR /src/CretProduct.Web
COPY src/CretProduct.Web/package.json src/CretProduct.Web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/CretProduct.Web/ ./
RUN npm run build

# The version of the SDK follows global.json.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0.405-noble@sha256:aff8e56307cc2389d1b07d60a2d9512402361d445be6e24630e1edf89ae50bcd AS build
ARG TARGETARCH
# The release passes its version; any other build carries the development version of Directory.Build.props.
ARG VERSION=
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/CretProduct.Api/ src/CretProduct.Api/
COPY --from=web /src/CretProduct.Api/wwwroot/ src/CretProduct.Api/wwwroot/
# Two platforms that unpack into the package cache at the same time lose each other's files.
RUN --mount=type=cache,id=cretproduct-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/CretProduct.Api --configuration Release --arch "$TARGETARCH" --no-self-contained \
        -p:UseAppHost=false ${VERSION:+-p:Version="$VERSION"} --output /app \
    && chmod -R u=rwX,go=rX /app \
    && mkdir /data

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble-chiseled@sha256:2721816bf06e13da5a162a9e3ee759ae475697f75730e25cca647976034896e0 AS service
ARG VERSION=
LABEL org.opencontainers.image.title="CretProduct" \
      org.opencontainers.image.description="Finds one specific product and brings back everything about it." \
      org.opencontainers.image.source="https://github.com/yveslaurentcreton/CretProduct" \
      org.opencontainers.image.licenses="MIT" \
      org.opencontainers.image.version="$VERSION"
WORKDIR /app
COPY --from=build /app/ ./
# A new volume mounted here belongs to the non-root user as well.
COPY --from=build --chown=$APP_UID:$APP_UID /data/ /data/
ENV Data__Directory=/data
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 CMD ["dotnet", "CretProduct.Api.dll", "healthcheck"]
ENTRYPOINT ["dotnet", "CretProduct.Api.dll"]

# Codex, which OpenAI publishes under the Apache License 2.0, with the one helper that its web search needs.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0.405-noble@sha256:aff8e56307cc2389d1b07d60a2d9512402361d445be6e24630e1edf89ae50bcd AS codex
ARG TARGETARCH
ARG CODEX_VERSION=0.180.0
ARG CODEX_SHA256_AMD64=237ce4730665925c4d49d870daf3a26605a24fdc60987abc939c47085ab44571
ARG CODEX_SHA256_ARM64=c023b0091a4ecbd300f3dccdda38c65b325149569afd3b23878a151ee6372c12
RUN case "$TARGETARCH" in \
        amd64) arch=x64 triple=x86_64-unknown-linux-musl sha=$CODEX_SHA256_AMD64 ;; \
        arm64) arch=arm64 triple=aarch64-unknown-linux-musl sha=$CODEX_SHA256_ARM64 ;; \
        *) echo "Codex has no build for $TARGETARCH" >&2; exit 1 ;; \
    esac \
    && curl -fsSL -o /tmp/codex.tgz "https://registry.npmjs.org/@openai/codex/-/codex-$CODEX_VERSION-linux-$arch.tgz" \
    && echo "$sha  /tmp/codex.tgz" | sha256sum --check - \
    && mkdir -p /opt/codex /codex \
    && tar -xzf /tmp/codex.tgz -C /opt/codex --strip-components=4 "package/vendor/$triple/bin" \
    && curl -fsSL -o /opt/codex/LICENSE "https://raw.githubusercontent.com/openai/codex/rust-v$CODEX_VERSION/LICENSE" \
    && curl -fsSL -o /opt/codex/NOTICE "https://raw.githubusercontent.com/openai/codex/rust-v$CODEX_VERSION/NOTICE" \
    && chmod -R a+rX /opt/codex

FROM service AS with-codex
LABEL org.opencontainers.image.licenses="MIT AND Apache-2.0"
COPY --from=codex /opt/codex/ /opt/codex/
COPY --from=codex --chown=$APP_UID:$APP_UID /codex/ /codex/
ENV CODEX_HOME=/codex Codex__Enabled=true Codex__Executable=/opt/codex/codex

# What is built when no variant is named.
FROM service
