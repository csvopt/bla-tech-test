# Task Manager frontend

Angular 22 frontend for the Task Manager API.

## Run locally

Start the backend on `http://localhost:5237`, then run:

```bash
pnpm install
pnpm start
```

Open `http://localhost:4200`. The Angular development proxy forwards `/api` requests to the backend, so no development CORS configuration is required.

Demo credentials:

```text
Email: demo@taskmanager.local
Password: Demo123!
```

## Verification

```bash
pnpm test
pnpm build
```

On Windows, keep the repository in a path without `#`, because Vite may otherwise fail to resolve dependencies. The current recommended location is `C:\Projects\bla-tech-test`.
