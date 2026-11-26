import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subject, catchError, map, of, switchMap } from 'rxjs';
import { Product } from '../../models/product.model';
import { CartService } from '../../services/cart.service';
import { ProductPage, ProductService } from '../../services/product.service';
import { ToastService } from '../../services/toast.service';

@Component({
  selector: 'app-product-list',
  standalone: true,
  imports: [CurrencyPipe, RouterLink, ReactiveFormsModule],
  templateUrl: './product-list.component.html'
})
export class ProductListComponent {
  private readonly service = inject(ProductService);
  private readonly cart = inject(CartService);
  private readonly toasts = inject(ToastService);
  private readonly destroy = inject(DestroyRef);
  private readonly requests = new Subject<number>();
  readonly filters = inject(FormBuilder).nonNullable.group({ search: '', category: '', sort: '' });
  readonly categories = signal<{ name: string; slug: string }[]>([]);
  readonly page = signal<ProductPage | null>(null);
  readonly loading = signal(true);
  readonly error = signal(false);
  readonly list = signal(false);

  constructor() {
    this.requests.pipe(switchMap(number => {
      this.loading.set(true);
      this.error.set(false);
      const filters = this.filters.getRawValue();
      return this.service.browse(number, filters.search, filters.category, filters.sort)
        .pipe(map(page => ({ page, error: false })), catchError(() => of({ page: null, error: true })));
    }), takeUntilDestroyed(this.destroy)).subscribe(result => {
      this.page.set(result.page);
      this.error.set(result.error);
      this.loading.set(false);
    });
    this.service.categories().pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next: categories => this.categories.set(categories),
      error: () => this.categories.set([])
    });
    this.load();
  }

  load(page = 1): void { this.requests.next(page); }

  add(product: Product): void {
    this.cart.addToCart(product);
    this.toasts.show(product.name + ' added to cart.', 'success');
  }
}
