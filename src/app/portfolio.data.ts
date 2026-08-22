export interface PortfolioProject {
  title: string;
  category: string;
  description: string;
  role: string;
  stack: string[];
  features: string[];
  caseStudy: string[];
  links: { label: string; url: string }[];
}

export const portfolioData = {
  profile: {
    name: 'Pratiksha Inje',
    role: 'Full Stack Developer',
    headline: 'Building scalable web applications with .NET & Angular.',
    description: 'I build modern business applications, REST APIs, real-time systems, and responsive user experiences using Angular, .NET, SQL Server, SignalR, and modern engineering practices.',
    email: 'pratikshainje59@gmail.com',
    resumeUrl: '#resume',
    githubUrl: 'https://github.com/pratiksha-inje',
    linkedInUrl: 'https://www.linkedin.com/in/pratiksha-inje'
  },
  about: 'I work across the full product surface: shaping responsive Angular interfaces, integrating .NET APIs, and connecting data-driven workflows to SQL Server. My focus is practical software that makes complex business operations easier to understand and run.',
  skills: [
    { group: 'Frontend', items: ['Angular', 'TypeScript', 'JavaScript', 'HTML5', 'CSS3', 'SCSS', 'Tailwind CSS', 'Reactive Forms', 'Responsive Design'] },
    { group: 'Backend', items: ['C#', '.NET', 'ASP.NET Core', 'Web API', 'Entity Framework Core', 'REST API', 'SignalR'] },
    { group: 'Database', items: ['SQL Server', 'T-SQL', 'Relational Database Design', 'Stored Procedures', 'Foreign Keys', 'Database Integration'] },
    { group: 'Tools & engineering', items: ['Git', 'GitHub', 'Visual Studio', 'VS Code', 'Postman', 'Swagger', 'Docker', 'API Integration', 'Debugging', 'Business Logic'] }
  ],
  workflow: ['Understand requirements', 'Analyze architecture', 'Design solution', 'Build Angular UI', 'Integrate APIs', 'Connect database', 'Test and debug', 'Validate and deliver'],
  projects: [
    {
      title: 'Golf Reception & Real-Time Queue Management',
      category: 'REAL-TIME BUSINESS APPLICATION',
      description: 'A reception and queue-management concept centered on waiting lists, customer flow, queue status, and responsive operational updates.',
      role: 'Full stack implementation and integration',
      stack: ['Angular', '.NET', 'Web API', 'SignalR', 'SQL Server'],
      features: ['Waiting list and customer queue', 'Customer creation and queue position', 'Status management and color states', 'Offer accepted and accepted customer flow', 'Checkout, bay status, and order navigation'],
      caseStudy: ['Business problem: reception teams need a clear view of customer flow and changing bay status.', 'Solution: an Angular operational UI connected to API services and a data layer, with real-time events represented as the update path.', 'Technical shape: Angular UI -> services -> .NET Web API -> SQL Server. Where SignalR is enabled, backend events -> hub -> Angular service -> real-time UI update.', 'Technical decisions: keep operational state visible, make status changes legible, and keep queue actions close to the current customer context.'],
      links: [{ label: 'GitHub', url: 'https://github.com/pratiksha-inje/my-awesome-website' }, { label: 'Live demo', url: '#contact' }]
    },
    {
      title: 'Goods & Venue Store Management System',
      category: 'ENTERPRISE BUSINESS APPLICATION',
      description: 'An enterprise business management application focused on grocery operations, goods management, venue/store management, and structured administrative workflows.',
      role: 'Angular frontend and business workflow development',
      stack: ['Angular', 'TypeScript', '.NET', 'Web API', 'SQL Server'],
      features: ['Grocery and goods management workflows', 'Store and venue administration', 'API-driven forms and validation', 'Structured business configuration', 'Data-driven CRUD operations'],
      caseStudy: ['Business context: operational teams need structured tools for managing grocery-focused goods and the stores or venues around them.', 'Project objective: make administrative workflows clear, consistent, and connected to the underlying business data.', 'Frontend architecture: standalone Angular components, reactive forms, reusable UI patterns, validation, and API-driven state.', 'Backend and data: the portfolio entry keeps the .NET, API, and SQL Server layers configurable until the source application is available for deeper verification.', 'Technical takeaway: complex business applications benefit from clear form states, deliberate validation, and interfaces designed around the workflow rather than isolated fields.'],
      links: [{ label: 'GitHub', url: 'https://github.com/pratiksha-inje/my-awesome-website' }, { label: 'Live demo', url: '#contact' }]
    },
    {
      title: 'Venue Configuration / Create Venue',
      category: 'BUSINESS CONFIGURATION',
      description: 'A configurable venue setup workflow for collecting business information through a guided, form-led experience.',
      role: 'Frontend workflow and API integration',
      stack: ['Angular', 'Reactive Forms', 'Web API', 'SQL Server'],
      features: ['Create venue workflow', 'Contact and address information', 'Business configuration fields', 'Validation and API integration'],
      caseStudy: ['Objective: provide a focused setup path for venue information and related business configuration.', 'Frontend: use reactive forms, clear field grouping, and validation feedback to make a multi-step workflow easier to complete.', 'Integration: connect the form to an API boundary and preserve clean data relationships for downstream store operations.'],
      links: [{ label: 'GitHub', url: 'https://github.com/pratiksha-inje/my-awesome-website' }, { label: 'Live demo', url: '#contact' }]
    }
  ],
  highlights: ['Angular application development', '.NET backend integration', 'REST API integration', 'SignalR real-time communication', 'SQL Server integration', 'Reactive and complex business forms', 'Queue and store management workflows', 'Frontend/backend debugging'],
  education: { degree: 'Add degree', institution: 'Add institution', location: 'Add location', year: 'Add year' },
  certifications: [{ name: 'Add certification', provider: 'Add provider', year: 'Add year' }]
};
