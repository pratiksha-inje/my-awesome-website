import { Component, DestroyRef, ElementRef, QueryList, ViewChildren, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-auth',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './auth.component.html'
})
export class AuthComponent {
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  readonly form = inject(FormBuilder).nonNullable.group({ email: ['', [Validators.required, Validators.email]] });
  readonly digits = signal(['', '', '', '', '', '']);
  readonly requested = signal(false);
  readonly busy = signal(false);
  readonly remaining = signal(0);
  readonly error = signal('');
  private timer?: ReturnType<typeof setInterval>;
  @ViewChildren('digit') private inputs?: QueryList<ElementRef<HTMLInputElement>>;

  constructor() {
    this.destroy.onDestroy(() => clearInterval(this.timer));
  }

  send(): void {
    if (this.form.invalid || this.busy() || this.remaining()) return;
    this.busy.set(true);
    this.error.set('');
    this.auth.sendOtp(this.form.controls.email.value.trim()).pipe(
      takeUntilDestroyed(this.destroy), finalize(() => this.busy.set(false))
    ).subscribe({
      next: result => {
        this.requested.set(true);
        this.digits.set(['', '', '', '', '', '']);
        this.remaining.set(result.resendAfterSeconds);
        clearInterval(this.timer);
        this.timer = setInterval(() => {
          this.remaining.update(value => Math.max(0, value - 1));
          if (!this.remaining()) clearInterval(this.timer);
        }, 1000);
        setTimeout(() => this.inputs?.first?.nativeElement.focus(), 0);
      },
      error: response => this.error.set(response.status === 429
        ? 'Please wait before requesting another code.' : 'Could not send the code. Try again.')
    });
  }

  onDigit(event: Event, index: number): void {
    const input = event.target as HTMLInputElement;
    const value = input.value.replace(/\D/g, '').slice(-1);
    input.value = value;
    this.digits.update(values => values.map((digit, i) => i === index ? value : digit));
    if (value && index < 5) this.inputs?.get(index + 1)?.nativeElement.focus();
  }

  onPaste(event: ClipboardEvent): void {
    const value = event.clipboardData?.getData('text').replace(/\D/g, '');
    if (value?.length !== 6) return;
    event.preventDefault();
    this.digits.set(value.split(''));
    this.inputs?.last?.nativeElement.focus();
  }

  onBackspace(event: Event, index: number): void {
    if (index > 0 && !(event.target as HTMLInputElement).value)
      this.inputs?.get(index - 1)?.nativeElement.focus();
  }

  changeEmail(): void {
    clearInterval(this.timer);
    this.remaining.set(0);
    this.requested.set(false);
    this.error.set('');
  }

  verify(): void {
    if (this.busy() || this.digits().join('').length !== 6) return;
    this.busy.set(true);
    this.error.set('');
    this.auth.verifyOtp(this.form.controls.email.value.trim(), this.digits().join('')).pipe(
      takeUntilDestroyed(this.destroy), finalize(() => this.busy.set(false))
    ).subscribe({
      next: () => {
        const redirect = this.route.snapshot.queryParamMap.get('redirect');
        void this.router.navigateByUrl(redirect && /^\/(b2b|accounting|checkout|orders(?:\/\d+)?)$/.test(redirect) ? redirect : '/products');
      },
      error: () => this.error.set('The code is incorrect or has expired.')
    });
  }
}
