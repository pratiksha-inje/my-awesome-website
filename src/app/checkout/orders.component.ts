import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, map, of, switchMap } from 'rxjs';
import { OrderView, PaymentService } from '../services/payment.service';

@Component({
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink],
  template: `
    <section class="store-wrap">
      @if (order(); as details) {
        <a routerLink="/orders">View orders</a>
        <h1>{{ confirmed ? 'Order received' : 'Order details' }}</h1>
        <article class="store-panel">
          <h2>Order #{{ details.id }}</h2>
          <p>{{ details.status === 'FulfillmentReview' ? 'Payment received. Stock is being reviewed.' : details.status }} · {{ details.createdAt | date:'mediumDate' }}</p>
          <ul class="store-lines">
            @for (line of details.items; track line.productId) {
              <li><span>{{ line.name }} × {{ line.quantity }}</span><span>{{ line.unitPrice * line.quantity | currency:'INR' }}</span></li>
            }
            <li><strong>Total</strong><strong>{{ details.totalAmount | currency:'INR' }}</strong></li>
          </ul>
        </article>
      } @else {
        <h1>Your orders</h1>
        @if (!loading() && !error() && !orders().length) { <p>You haven’t placed an order yet. <a routerLink="/products">Browse products</a>.</p> }
        <div class="order-list">
          @for (entry of orders(); track entry.id) {
            <a class="store-panel order-link" [routerLink]="['/orders', entry.id]">
              <strong>Order #{{ entry.id }}</strong><span>{{ entry.createdAt | date:'mediumDate' }}</span><span>{{ entry.status }}</span><span>{{ entry.totalAmount | currency:'INR' }}</span>
            </a>
          }
        </div>
      }
      @if (loading()) { <div class="store-skeleton" role="status">Loading orders…</div> }
      @if (error()) { <p class="store-error" role="alert">Could not load the requested orders.</p><a routerLink="/products">Continue shopping</a> }
    </section>
  `
})
export class OrdersComponent {
  readonly order = signal<OrderView | null>(null);
  readonly orders = signal<OrderView[]>([]);
  readonly loading = signal(true);
  readonly error = signal(false);
  readonly confirmed = inject(ActivatedRoute).snapshot.queryParamMap.has('confirmed');

  constructor() {
    const payments = inject(PaymentService);
    inject(ActivatedRoute).paramMap.pipe(switchMap(params => {
      this.loading.set(true);
      const id = params.get('id');
      return (id ? payments.order(id).pipe(map(order => [order])) : payments.orders()).pipe(
        map(values => ({ values, detail: !!id, error: false })),
        catchError(() => of({ values: [], detail: !!id, error: true }))
      );
    }), takeUntilDestroyed(inject(DestroyRef))).subscribe(result => {
      this.error.set(result.error);
      this.order.set(result.detail ? result.values[0] ?? null : null);
      this.orders.set(result.detail ? [] : result.values);
      this.loading.set(false);
    });
  }
}
