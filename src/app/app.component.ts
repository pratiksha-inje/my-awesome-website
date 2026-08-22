import { CommonModule, DOCUMENT } from '@angular/common';
import { Component, HostListener, Inject } from '@angular/core';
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
  isLight = false;
  submitting = false;
  sent = false;
  submitError = false;
  activeProject: number | null = null;
  readonly contactForm = this.formBuilder.group({
    name: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    message: ['', [Validators.required, Validators.minLength(10)]]
  });

  constructor(private readonly formBuilder: FormBuilder, @Inject(DOCUMENT) private readonly document: Document) {}

  @HostListener('window:scroll')
  onScroll(): void {
    const root = this.document.documentElement;
    const progress = root.scrollHeight - window.innerHeight;
    root.style.setProperty('--scroll-progress', `${progress ? (window.scrollY / progress) * 100 : 0}%`);
  }

  toggleTheme(): void {
    this.isLight = !this.isLight;
    this.document.documentElement.classList.toggle('light-mode', this.isLight);
  }

  closeMenu(): void { this.menuOpen = false; }

  submitContact(): void {
    if (this.contactForm.invalid) {
      this.contactForm.markAllAsTouched();
      return;
    }
    const { name, email, message } = this.contactForm.getRawValue();
    const subject = encodeURIComponent(`Portfolio enquiry from ${name}`);
    const body = encodeURIComponent(`Name: ${name}\nEmail: ${email}\n\n${message}`);
    this.document.location.href = `mailto:${this.data.profile.email}?subject=${subject}&body=${body}`;
    this.submitting = false;
    this.sent = true;
    this.contactForm.reset();
  }
}
