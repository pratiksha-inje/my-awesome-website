import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';

import { ContactService } from '../services/contact.service';
import { ToastService } from '../services/toast.service';

@Component({
  selector: 'app-contact',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <section class="bg-paper px-6 py-24 text-ink lg:px-8 lg:py-32"><div class="mx-auto grid max-w-7xl gap-16 lg:grid-cols-[.8fr_1.2fr]"><div><p class="font-display text-sm font-bold uppercase tracking-[.25em] text-coral">Contact UrbanMart</p><h1 class="mt-5 font-display text-5xl font-bold leading-none sm:text-7xl">We are here<br><span class="text-coral">to help.</span></h1><p class="mt-8 max-w-sm text-lg leading-8 text-ink/65">Have a question about a product, order, or delivery? Send us a message and our team will get back to you.</p><div class="mt-12 border-t border-ink/15 pt-5 text-sm font-semibold">support&#64;urbanmart.com</div></div><form [formGroup]="contactForm" (ngSubmit)="submit()" class="rounded-3xl bg-ink p-7 text-paper sm:p-10"><label class="block text-sm font-bold" for="name">Name</label><input id="name" formControlName="name" class="mt-3 w-full border-b border-paper/30 bg-transparent px-0 py-3 outline-none transition focus:border-coral" placeholder="Your name"><p *ngIf="showError('name')" class="mt-2 text-sm text-coral">Please enter your name.</p><label class="mt-8 block text-sm font-bold" for="email">Email</label><input id="email" type="email" formControlName="email" class="mt-3 w-full border-b border-paper/30 bg-transparent px-0 py-3 outline-none transition focus:border-coral" placeholder="you@example.com"><p *ngIf="showError('email')" class="mt-2 text-sm text-coral">Enter a valid email address.</p><label class="mt-8 block text-sm font-bold" for="message">Message</label><textarea id="message" rows="4" formControlName="message" class="mt-3 w-full resize-none border-b border-paper/30 bg-transparent px-0 py-3 outline-none transition focus:border-coral" placeholder="How can we help?"></textarea><p *ngIf="showError('message')" class="mt-2 text-sm text-coral">Please enter a message.</p><button type="submit" [disabled]="contactForm.invalid || submitting" class="mt-10 rounded-full bg-coral px-7 py-3 font-bold text-ink transition hover:bg-paper disabled:cursor-not-allowed disabled:opacity-50"><span *ngIf="submitting" class="mr-2 inline-block h-3 w-3 animate-spin rounded-full border-2 border-ink border-t-transparent"></span>{{ submitting ? 'Sending...' : 'Send message →' }}</button><p *ngIf="sent" class="mt-5 text-moss">Thanks. Your message has been sent.</p></form></div></section>
  `
})
export class ContactComponent {
  submitting = false;
  sent = false;
  contactForm = this.formBuilder.group({ name: ['', Validators.required], email: ['', [Validators.required, Validators.email]], message: ['', Validators.required] });

  constructor(
    private readonly formBuilder: FormBuilder,
    private readonly contactService: ContactService,
    private readonly toastService: ToastService
  ) {}

  submit(): void {
    if (this.contactForm.invalid) {
      this.contactForm.markAllAsTouched();
      return;
    }

    this.submitting = true;
    this.sent = false;
    this.contactService.sendMessage(this.contactForm.getRawValue() as { name: string; email: string; message: string })
      .pipe(finalize(() => this.submitting = false))
      .subscribe({
        next: () => {
          this.sent = true;
          this.contactForm.reset();
          this.toastService.show('Your message has been sent.', 'success');
        },
        error: () => this.toastService.show('We could not send your message. Please try again.', 'error')
      });
  }

  showError(controlName: 'name' | 'email' | 'message'): boolean {
    const control = this.contactForm.controls[controlName];
    return control.invalid && (control.touched || control.dirty);
  }
}
