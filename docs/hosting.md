# On your own network

CretProduct has no sign-in. Whoever reaches it can look products up at the expense
of your provider, up to the daily maximum, and can change the providers. So decide
first who reaches it:

| You want | Do this |
| --- | --- |
| To use it on one machine | Nothing: that is what the Compose file does |
| Other devices on a network that you trust | [Open the port](#on-a-network-you-trust) |
| A name with HTTPS, or a sign-in | [Put a reverse proxy in front](#with-https-and-a-sign-in) |

Do not put it on the internet without a sign-in in front of it.

One instance serves many users and systems. Do not start a second one on the same
data: it stores everything in one SQLite file.

## On a network you trust

In `compose.yaml`, open the port for other devices and name the addresses under
which they reach it:

```yaml
    ports:
      - "8080:8080"
    environment:
      AllowedHosts: products.example.com;localhost
```

`AllowedHosts` holds the host names or IP addresses, separated by `;`, that stand in
the address bar. CretProduct refuses every other name, so a web page elsewhere
cannot reach it through a name of its own.

Then run `docker compose up --detach --wait` again. Docker opens a published port
past most host firewalls. To open it on one network card only, put the address of
that card before the port, as in `"192.0.2.1:8080:8080"`.

## With HTTPS and a sign-in

Any reverse proxy will do: it forwards to port 8080 and passes the host name on.
This example uses [Caddy](https://caddyserver.com/), which gets its own
certificates. Create two files beside `compose.yaml`:

`compose.proxy.yaml`

```yaml
services:
  cretproduct:
    # Only the proxy reaches it now.
    ports: !reset []
    environment:
      AllowedHosts: products.example.com

  caddy:
    image: caddy:2
    restart: unless-stopped
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./Caddyfile:/etc/caddy/Caddyfile:ro
      - caddy:/data

volumes:
  caddy:
```

`Caddyfile`

```text
products.example.com {
	basic_auth {
		alex <hash of the password>
	}
	reverse_proxy cretproduct:8080
}
```

1. Replace `products.example.com` by your own name in both files. It has to lead to
   this machine.
2. Make the hash of a password and put it in the `Caddyfile`:

   ```sh
   docker run --rm -it caddy:2 caddy hash-password
   ```

3. Start both, and open `https://` with your name:

   ```sh
   docker compose --file compose.yaml --file compose.proxy.yaml up --detach --wait
   ```

For a name that exists on your own network only, add the line `tls internal` above
`basic_auth`. Caddy then signs the certificate itself, and your devices warn until
they trust Caddy's root certificate.

Another system that [uses the API](api.md) signs in with the same name and password.
If you have a proxy with single sign-on, use that instead of `basic_auth`.

## With Podman

Podman runs the same image. As a service of your own user, with
[Quadlet](https://docs.podman.io/en/latest/markdown/podman-systemd.unit.5.html),
create `~/.config/containers/systemd/cretproduct.container`:

<!-- x-release-please-start-version -->

```ini
[Unit]
Description=CretProduct

[Container]
Image=ghcr.io/yveslaurentcreton/cretproduct:0.1.0
ContainerName=cretproduct
PublishPort=8080:8080
Volume=cretproduct-data:/data
Environment=Lookups__MaximumPerDay=50
ReadOnly=true
Tmpfs=/tmp
DropCapability=all
NoNewPrivileges=true

[Service]
Restart=always

[Install]
WantedBy=default.target
```

<!-- x-release-please-end -->

```sh
systemctl --user daemon-reload
systemctl --user start cretproduct
```

Other devices reach this port too; for this machine only, write
`PublishPort=127.0.0.1:8080:8080`. `loginctl enable-linger` keeps CretProduct running
when you are not signed in. For Codex, take the image with `-codex` behind the version
and add `Volume=cretproduct-codex:/codex`.

## On Kubernetes

One pod with one volume. Save this as `cretproduct.yaml` and run
`kubectl apply --filename cretproduct.yaml`:

<!-- x-release-please-start-version -->

```yaml
apiVersion: v1
kind: PersistentVolumeClaim
metadata:
  name: cretproduct
spec:
  accessModes: [ReadWriteOnce]
  resources:
    requests:
      storage: 5Gi
---
apiVersion: apps/v1
kind: Deployment
metadata:
  name: cretproduct
spec:
  replicas: 1
  # Never two pods on one database.
  strategy:
    type: Recreate
  selector:
    matchLabels:
      app: cretproduct
  template:
    metadata:
      labels:
        app: cretproduct
    spec:
      securityContext:
        runAsNonRoot: true
        runAsUser: 1654
        runAsGroup: 1654
        fsGroup: 1654
      containers:
        - name: cretproduct
          image: ghcr.io/yveslaurentcreton/cretproduct:0.1.0
          ports:
            - name: http
              containerPort: 8080
          env:
            - name: Lookups__MaximumPerDay
              value: "50"
          readinessProbe:
            httpGet:
              path: /health
              port: http
          livenessProbe:
            httpGet:
              path: /health
              port: http
          securityContext:
            readOnlyRootFilesystem: true
            allowPrivilegeEscalation: false
            capabilities:
              drop: [ALL]
          volumeMounts:
            - name: data
              mountPath: /data
            - name: tmp
              mountPath: /tmp
      volumes:
        - name: data
          persistentVolumeClaim:
            claimName: cretproduct
        - name: tmp
          emptyDir: {}
---
apiVersion: v1
kind: Service
metadata:
  name: cretproduct
spec:
  selector:
    app: cretproduct
  ports:
    - name: http
      port: 80
      targetPort: http
```

<!-- x-release-please-end -->

Give it a name with your own Ingress or Gateway, and put the sign-in there. When you
set `AllowedHosts`, give both probes that host name, or Kubernetes stops the pod:

```yaml
            httpGet:
              path: /health
              port: http
              httpHeaders:
                - name: Host
                  value: products.example.com
```

For Codex, take the image with `-codex` behind the version, and mount a second volume
at `/codex`.

## On a NAS or in a container manager

What takes a Compose file can run CretProduct, such as a stack in Portainer or a
project in the Container Manager of a Synology NAS. Paste `compose.yaml`, change the
`ports` as [above](#on-a-network-you-trust), and start it. Everything is kept in the
volume `data`; replace it by a folder of the NAS if you prefer, and make that folder
writable for the user `1654`.
