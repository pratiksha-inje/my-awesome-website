interface PortfolioProject {
  id: string;
  title: string;
  category: string;
  description: string;
  stack: string[];
  caseStudy: { title: string; text: string }[];
  sourceUrl?: string;
  preview?: { url: string; alt: string };
}

const projects: PortfolioProject[] = [
  {
    id: 'urbanmart',
    title: 'UrbanMart',
    category: 'Personal project · Commerce and accounting',
    description: 'A storefront with email OTP and Razorpay checkout, plus B2B credit orders, invoicing, and accounting reports.',
    stack: ['Angular', 'ASP.NET Core 8', 'EF Core', 'SQL Server', 'Razorpay', 'MCP'],
    preview: {
      url: 'assets/urbanmart-catalog.png',
      alt: 'UrbanMart catalog with category filters and three sample products'
    },
    sourceUrl: 'https://github.com/pratiksha-inje/my-awesome-website/tree/master',
    caseStudy: [
      { title: 'Commerce and identity', text: 'Built an Angular storefront, cart, and order history. The .NET API issues JWTs after email OTP verification. Checkout calculates totals from stored prices and verifies Razorpay signatures, captured amounts, and currency.' },
      { title: 'B2B credit and retries', text: 'Added company-specific prices, pack quantities, payment terms, and credit limits. A SQL transaction locks the organization before checking exposure. It records the order, invoice, inventory movements, and journal together. Retried requests reuse the existing order.' },
      { title: 'Accounting and MCP', text: 'Implemented double-entry journals, GST splits, moving-average inventory costing, and trial balance, profit and loss, and balance sheet reports. SQL triggers protect posted journals. Five read-only MCP tools expose catalog, stock, order status, trial balance, and credit data with role and ownership checks.' },
      { title: 'Verification', text: 'Passed 13 backend and 7 Angular tests. Used simulated payment responses for the full checkout test and tested the B2B and accounting screens in Chrome at four viewport widths.' }
    ]
  },
  {
    id: 'bitmart',
    title: 'BITMart',
    category: 'Team project · Venue onboarding',
    description: 'A guided venue setup workflow with reusable forms, live status updates, and an Android APK built with Capacitor.',
    stack: ['Angular 21', 'Reactive Forms', 'REST APIs', 'SignalR', 'Capacitor'],
    caseStudy: [
      { title: 'Workflow', text: 'Venue onboarding collects contact, banking, tax, and legal information across several steps.' },
      { title: 'My contribution', text: 'Developed multi-step Angular Reactive Forms, reusable components, and dynamic validation across the onboarding modules. Integrated REST APIs for venue data and used SignalR to refresh venue status in real time.' },
      { title: 'Android delivery', text: 'Wrapped the Angular app with Capacitor and built an Android APK.' }
    ]
  },
  {
    id: 'tech-finance',
    title: 'Tech Finance',
    category: 'Team project · Finance',
    description: 'Transaction processing, invoice generation, and payment status tracking.',
    stack: ['Angular', 'ASP.NET Core', 'ADO.NET', 'SQL Server'],
    caseStudy: [
      { title: 'My contribution', text: 'Contributed to transaction processing and SQL Server operations for financial reporting. Built invoice generation and payment status tracking and implemented role-based access for customer and administrative workflows.' }
    ]
  },
  {
    id: 'ts-testify',
    title: 'TS Testify',
    category: 'Team project · Assessments',
    description: 'A psychological assessment platform with automated scoring, certificates, and dashboards.',
    stack: ['C#', 'ASP.NET MVC', 'SQL Server', 'jQuery'],
    caseStudy: [
      { title: 'My contribution', text: 'Developed modules for administrators, candidates, and subject matter experts. Implemented automated scoring, psychological profiling, certificate generation, and dashboards for subscriptions, attempts, and revenue.' }
    ]
  },
  {
    id: 'society-connect',
    title: 'Society Connect',
    category: 'Team project · Desktop',
    description: 'A Windows application for resident records, maintenance fees, and community operations.',
    stack: ['C#', 'WinForms', 'ADO.NET', 'SQL Server'],
    caseStudy: [
      { title: 'My contribution', text: 'Built features for resident profiles, flat allocation, visitor logs, and staff management. Implemented monthly maintenance fees, expense tracking, complaints, vehicle tracking, and parking allocation.' }
    ]
  }
];

export const portfolioData = {
  profile: {
    name: 'Pratiksha Inje',
    role: 'Full Stack Developer',
    location: 'Hyderabad, India',
    description: 'I build business applications with Angular, ASP.NET Core, and SQL Server, from onboarding and financial workflows to real-time updates and Android delivery.',
    email: 'pratikshainje59@gmail.com',
    resumeUrl: 'assets/Pratiksha_Inje_Full_Stack_Developer_DotNet_Angular.pdf',
    githubUrl: 'https://github.com/pratiksha-inje',
    linkedInUrl: 'https://www.linkedin.com/in/pratiksha-inje'
  },
  skills: [
    { group: 'Frontend', evidence: 'Built multi-step onboarding forms and commerce dashboards.', items: ['Angular', 'TypeScript', 'Signals', 'RxJS', 'Reactive Forms', 'Bootstrap'] },
    { group: 'APIs and security', evidence: 'Integrated JWT authentication, role checks, and payment verification.', items: ['C#', 'ASP.NET Core Web API', 'ASP.NET MVC', 'JWT', 'RBAC', 'Swagger'] },
    { group: 'Data and transactions', evidence: 'Worked on query optimization, invoicing, and balanced journal posting.', items: ['SQL Server', 'EF Core', 'LINQ', 'ADO.NET', 'T-SQL', 'Indexes'] },
    { group: 'Integration and delivery', evidence: 'Implemented live status updates and packaged an Angular app for Android.', items: ['SignalR', 'Capacitor', 'MCP', 'Postman', 'Git', 'Jasmine', 'Karma'] }
  ],
  experience: [
    {
      company: 'OTOBIT Private Limited', location: 'Hyderabad', dates: 'May 2026 – Present',
      contributions: [
        'Build reusable Angular 21 components and dynamic Reactive Forms, using Signals and RxJS for state.',
        'Integrate ASP.NET Core APIs and implement live status updates with SignalR.'
      ]
    },
    {
      company: 'Techsum Technology', location: 'Pune', dates: 'August 2024 – April 2026',
      contributions: [
        'Developed REST APIs and business logic with ASP.NET Core, EF Core, and LINQ. Implemented JWT authentication and role-based access.',
        'Improved database performance by 62% by optimizing SQL queries, stored procedures, joins, and indexes.'
      ]
    }
  ],
  projects,
  education: { degree: 'B.Sc. in Computer Science', institution: 'Shivaji University', location: 'Kolhapur', year: 'June 2024' }
};
