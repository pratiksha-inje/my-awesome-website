import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, of, switchMap } from 'rxjs';
import { Product } from '../../models/product.model';
import { CartService } from '../../services/cart.service';
import { ProductService } from '../../services/product.service';
import { ToastService } from '../../services/toast.service';

@Component({
  standalone: true,
  imports: [CurrencyPipe, RouterLink],
  template: `
    <section class="store-wrap">
      <a routerLink="/products">All products</a>
      @if (loading()) { <div class="store-skeleton" role="status">Loading product…</div> }
      @if (product(); as item) {
        <div class="checkout-grid">
          @if (item.imageUrl) {
            <figure class="product-gallery">
              <button type="button" class="product-image-button" [attr.aria-label]="'Enlarge photo of ' + item.name" (click)="gallery.showModal()">
                <img class="product-photo" [src]="item.imageUrl" [alt]="item.name">
              </button>
              <dialog #gallery class="gallery-dialog" [attr.aria-label]="'Photo of ' + item.name">
                <form method="dialog"><button class="store-secondary" type="submit" autofocus>Close photo</button></form>
                <img class="product-photo" [src]="item.imageUrl" [alt]="item.name">
              </dialog>
            </figure>
          }
          <article class="store-panel">
            <h1>{{ item.name }}</h1>
            <p>{{ item.description }}</p>
            <p><strong>{{ item.price | currency:'INR' }}</strong></p>
            <p>{{ item.stock ? item.stock + ' in stock' : 'Out of stock' }}</p>
            @if (item.stock) {
              <label for="product-qty">Quantity</label>
              <input id="product-qty" type="number" min="1" [max]="item.stock" [value]="quantity()" (change)="changeQuantity($event, item.stock)">
              <button class="store-button" type="button" (click)="add(item)">Add to cart</button>
            }
          </article>
        </div>
      } @else if (!loading()) { <p class="store-error" role="alert">This product could not be loaded.</p> }
    </section>
  `
})
export class ProductDetailComponent {
  private readonly cart = inject(CartService);
  private readonly toasts = inject(ToastService);
  readonly product = signal<Product | null>(null);
  readonly loading = signal(true);
  readonly quantity = signal(1);

  constructor() {
    const service = inject(ProductService);
    inject(ActivatedRoute).paramMap.pipe(
      switchMap(params => {
        this.loading.set(true);
        return service.getProductById(Number(params.get('id'))).pipe(catchError(() => of(null)));
      }), takeUntilDestroyed(inject(DestroyRef))
    ).subscribe(product => {
      this.product.set(product);
      this.quantity.set(1);
      this.loading.set(false);
    });
  }

  changeQuantity(event: Event, stock: number): void {
    const input = event.target as HTMLInputElement;
    const next = Math.max(1, Math.min(stock, Math.floor(input.valueAsNumber) || 1));
    input.value = String(next);
    this.quantity.set(next);
  }

  add(product: Product): void {
    this.cart.addToCart(product, this.quantity());
    this.toasts.show(product.name + ' added to cart.', 'success');
  }
}
