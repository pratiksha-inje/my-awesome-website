import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { CartService } from '../services/cart.service';
import { AccountCart, PaymentProof, PaymentService } from '../services/payment.service';

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [CurrencyPipe, ReactiveFormsModule, RouterLink],
  templateUrl: './checkout.component.html'
})
export class CheckoutComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly payments = inject(PaymentService);
  private readonly localCart = inject(CartService);
  private readonly router = inject(Router);
  readonly cart = signal<AccountCart | null>(null);
  readonly loading = signal(true);
  readonly paying = signal(false);
  readonly error = signal('');
  readonly proof = signal<PaymentProof | null>(null);
  readonly form = inject(FormBuilder).nonNullable.group({
    recipient: ['', [Validators.required, Validators.maxLength(120)]],
    address: ['', [Validators.required, Validators.maxLength(400)]],
    city: ['', [Validators.required, Validators.maxLength(120)]],
    placeOfSupply: ['36', [Validators.required, Validators.pattern(/^[0-9]{2}$/)]],
    postalCode: ['', [Validators.required, Validators.pattern(/^[0-9]{6}$/)]]
  });

  ngOnInit(): void { void this.loadCart(); }

  async loadCart(): Promise<void> {
    this.error.set('');
    this.loading.set(true);
    try {
      this.cart.set(await this.localCart.refresh());
    } catch {
      this.error.set('Could not load your checkout cart. Check product availability or try again.');
    } finally { this.loading.set(false); }
  }

  async pay(): Promise<void> {
    if (this.paying() || this.form.invalid || !this.cart()?.items.length) {
      this.form.markAllAsTouched();
      return;
    }
    this.paying.set(true);
    this.error.set('');
    try {
      if (!this.proof()) {
        const payment = await firstValueFrom(this.payments.createOrder(this.form.getRawValue()));
        this.proof.set(await this.payments.openCheckout(payment, this.auth.getCurrentUser()?.email));
      }
      const proof = this.proof();
      if (!proof) return;
      const order = await firstValueFrom(this.payments.verifyPayment(proof));
      void this.localCart.refresh().catch(() => {});
      await this.router.navigate(['/orders', order.id], { queryParams: { confirmed: true } });
    } catch (error) {
      this.error.set(this.proof()
        ? 'Payment could not be confirmed yet. Retry verification before starting a new payment.'
        : error instanceof Error && error.name === 'Error' ? error.message : 'Could not start payment. Please try again.');
    } finally { this.paying.set(false); }
  }
}
