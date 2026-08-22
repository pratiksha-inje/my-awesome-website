# Pratiksha Inje | Developer Portfolio

A responsive Angular portfolio for Pratiksha Inje, a Full Stack Developer focused on Angular, .NET, Web APIs, SQL Server, real-time systems, and business applications.

## Setup

```bash
npm install
npm start
```

Open `http://localhost:4200/`. Create a production bundle with `npm run build`.

The portfolio is frontend-only. No backend endpoint is assumed. Contact submissions use a local validation flow and the configurable email/social links in `src/app/portfolio.data.ts`.

## Architecture

The app is a standalone Angular 17 application with a centralized content model:

```text
Angular UI -> portfolio.data.ts
Angular reactive form -> configurable mail/contact boundary
Business application reference architecture: Angular UI -> .NET Web API -> SQL Server
```

All profile, skills, experience, project, social, resume, education, and certification content is kept in `src/app/portfolio.data.ts`.

## Stack

![Angular](https://img.shields.io/badge/Angular-17-DD0031?logo=angular&logoColor=white)
![TypeScript](https://img.shields.io/badge/TypeScript-5.4-3178C6?logo=typescript&logoColor=white)
![CSS](https://img.shields.io/badge/CSS-responsive-1572B6?logo=css3&logoColor=white)

## Project evidence

The available repository contained Angular starter applications but no inspectable .NET controllers, SignalR hubs, database entities, or domain services. The project entries are therefore editable portfolio narratives based on the work supplied in the brief and do not claim unavailable metrics or employer details.

## Configuration placeholders

Update `src/app/portfolio.data.ts` with the real email, GitHub URL, LinkedIn URL, resume path, employer history, education, certifications, and live project links before publishing.

## Deployment

Live portfolio: `https://your-domain.example/`
