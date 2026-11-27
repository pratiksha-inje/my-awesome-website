import { CommonModule, DOCUMENT } from '@angular/common';
import { ChangeDetectorRef, Component, Inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { portfolioData } from './portfolio.data';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent {
  readonly data = portfolioData;
  menuOpen = false;
  isLight = true;
  draftPrepared = false;
  activeProject: (typeof portfolioData.projects)[number] | null = null;
  private caseTrigger: HTMLButtonElement | null = null;
  readonly contactForm = this.formBuilder.group({
    name: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    message: ['', [Validators.required, Validators.minLength(10)]]
  });

  constructor(private readonly formBuilder: FormBuilder, private readonly changeDetector: ChangeDetectorRef, @Inject(DOCUMENT) private readonly document: Document) {}

  toggleTheme(): void {
    this.isLight = !this.isLight;
    this.document.documentElement.classList.toggle('dark-mode', !this.isLight);
  }

  closeMenu(): void { this.menuOpen = false; }

  openCaseStudy(project: (typeof portfolioData.projects)[number], dialog: HTMLDialogElement, trigger: HTMLButtonElement): void {
    this.activeProject = project;
    this.caseTrigger = trigger;
    this.changeDetector.detectChanges();
    dialog.showModal();
  }

  onCaseStudyClose(): void {
    this.activeProject = null;
    this.caseTrigger?.focus();
    this.caseTrigger = null;
  }

  submitContact(): void {
    this.draftPrepared = false;
    if (this.contactForm.invalid) {
      this.contactForm.markAllAsTouched();
      return;
    }
    const { name, email, message } = this.contactForm.getRawValue();
    const subject = encodeURIComponent(`Portfolio enquiry from ${name}`);
    const body = encodeURIComponent(`Name: ${name}\nEmail: ${email}\n\n${message}`);
    this.document.location.href = `mailto:${this.data.profile.email}?subject=${subject}&body=${body}`;
    this.draftPrepared = true;
  }
}
