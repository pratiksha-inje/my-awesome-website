# Pratiksha Inje | Developer Portfolio

A standalone Angular 17 portfolio for Pratiksha Inje, a full stack developer working with Angular, ASP.NET Core, SQL Server, SignalR, and Capacitor.

## Run locally

```powershell
npm ci
npm start
```

Open [http://localhost:4200](http://localhost:4200). Update profile, experience, skills, education, projects, and links in [portfolio.data.ts](src/app/portfolio.data.ts). The contact form validates the fields and opens a draft in the visitor's email app.

## Selected work

- **UrbanMart** — Angular commerce, an ASP.NET Core API, B2B credit and invoicing, accounting reports, and a read-only MCP server. The portfolio includes a screenshot of its development catalog and a link to the source. [UrbanMart repository](https://github.com/pratiksha-inje/my-awesome-website/tree/master)
- **BITMart** — Angular venue onboarding with Reactive Forms, REST APIs, SignalR status updates, and an Android APK built with Capacitor.

## Build and test

```powershell
npm run build -- --configuration production --base-href=/my-awesome-website/
npm test -- --watch=false --browsers=ChromeHeadless
```

The production files are in `dist/portfolio/browser/`. The GitHub Pages workflow builds from `portfolio-site`.
