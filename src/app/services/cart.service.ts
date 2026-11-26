import { Injectable, inject, signal } from '@angular/core';
import { BehaviorSubject, firstValueFrom } from 'rxjs';
import { CartItem, CartSummary } from '../models/cart.model';
import { Product } from '../models/product.model';
import { AuthService } from './auth.service';
import { AccountCart, PaymentService } from './payment.service';

@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly auth = inject(AuthService);
  private readonly payments = inject(PaymentService);
  private readonly storageKey = 'ecommerce-cart-items';
  private readonly cart = new BehaviorSubject<CartItem[]>(this.loadGuestCart());
  private queue: Promise<unknown> = Promise.resolve();
  readonly items$ = this.cart.asObservable();
  readonly error = signal('');
  readonly busy = signal(false);

  constructor() {
    this.auth.user$.subscribe(user => {
      this.error.set('');
      if (!user) this.cart.next(this.loadGuestCart());
      else void this.refresh().catch(() => {});
    });
  }

  getCartItems(): CartItem[] { return this.cart.value.map(item => ({ ...item })); }

  getCartSummary(): CartSummary {
    const items = this.getCartItems();
    return { userId: 1, items, totalAmount: items.reduce((total, item) => total + item.unitPrice * item.quantity, 0) };
  }

  addToCart(product: Partial<Product> & Pick<Product, 'id' | 'name' | 'price'>, quantity = 1): void {
    if (this.signedIn()) {
      this.runEdit(async payments => {
        const account = await this.mergeGuestCart(payments);
        const current = account.items.find(item => item.id === product.id)?.quantity ?? 0;
        return firstValueFrom(payments.setItem(product.id, Math.min(product.stock ?? 99, 99, current + quantity)));
      });
      return;
    }
    const items = this.getCartItems();
    const current = items.find(item => item.productId === product.id)?.quantity ?? 0;
    const next = Math.min(product.stock ?? 99, 99, current + quantity);
    if (next <= 0) return;
    const item: CartItem = {
      productId: product.id, productName: product.name, productImageUrl: product.imageUrl ?? '',
      quantity: next, unitPrice: product.price, totalPrice: next * product.price
    };
    this.persistGuest([...items.filter(line => line.productId !== product.id), item]);
  }

  removeFromCart(productId: number): void {
    if (this.signedIn()) this.runEdit(async payments => {
      await this.mergeGuestCart(payments);
      return firstValueFrom(payments.removeItem(productId));
    });
    else this.persistGuest(this.getCartItems().filter(item => item.productId !== productId));
  }

  updateQuantity(productId: number, quantity: number): void {
    const next = Math.max(0, Math.min(99, Math.floor(quantity) || 0));
    if (!next) { this.removeFromCart(productId); return; }
    if (this.signedIn()) this.runEdit(async payments => {
      await this.mergeGuestCart(payments);
      return firstValueFrom(payments.setItem(productId, next));
    });
    else this.persistGuest(this.getCartItems().map(item => item.productId === productId
      ? { ...item, quantity: next, totalPrice: item.unitPrice * next } : item));
  }

  clearCart(): void {
    if (this.signedIn()) this.runEdit(async payments => {
      let account = await this.mergeGuestCart(payments);
      for (const item of account.items) account = await firstValueFrom(payments.removeItem(item.id));
      return account;
    });
    else this.persistGuest([]);
  }

  cartCount(): number { return this.cart.value.reduce((count, item) => count + item.quantity, 0); }

  refresh(): Promise<AccountCart> { return this.enqueue(payments => this.mergeGuestCart(payments)); }

  private signedIn(): boolean { return this.auth.isAuthenticated(); }

  private runEdit(operation: (payments: PaymentService) => Promise<AccountCart>): void {
    void this.enqueue(operation).catch(() => {});
  }

  private enqueue(operation: (payments: PaymentService) => Promise<AccountCart>): Promise<AccountCart> {
    const token = this.auth.token();
    const payments = this.payments;
    const pending = this.queue.then(async () => {
      if (!token || this.auth.token() !== token) throw new Error('Sign in to use your account cart.');
      this.busy.set(true);
      this.error.set('');
      try {
        const account = await operation(payments);
        if (this.auth.token() === token) this.cart.next(account.items.map(item => ({
          productId: item.id, productName: item.name, productImageUrl: '',
          quantity: item.quantity, unitPrice: item.price, totalPrice: item.quantity * item.price
        })));
        return account;
      } catch (error) {
        if (this.auth.token() === token) this.error.set('Could not update the cart. Check stock and try again.');
        throw error;
      } finally { this.busy.set(false); }
    });
    this.queue = pending.catch(() => {});
    return pending;
  }

  private async mergeGuestCart(payments: PaymentService): Promise<AccountCart> {
    const token = this.auth.token();
    let account = await firstValueFrom(payments.cart());
    const guest = this.loadGuestCart();
    for (const item of guest) {
      if (!token || this.auth.token() !== token) throw new Error('The active session changed.');
      const current = account.items.find(line => line.id === item.productId);
      if ((current?.quantity ?? 0) < item.quantity)
        account = await firstValueFrom(payments.setItem(item.productId, item.quantity));
    }
    if (!token || this.auth.token() !== token) throw new Error('The active session changed.');
    if (guest.length && typeof localStorage !== 'undefined')
      localStorage.removeItem(this.storageKey);
    return account;
  }

  private persistGuest(items: CartItem[]): void {
    this.cart.next(items);
    if (typeof localStorage !== 'undefined') localStorage.setItem(this.storageKey, JSON.stringify(items));
  }

  private loadGuestCart(): CartItem[] {
    if (typeof localStorage === 'undefined') return [];
    try {
      const value: unknown = JSON.parse(localStorage.getItem(this.storageKey) ?? '[]');
      return Array.isArray(value) ? value.filter((line: CartItem) => line && Number.isInteger(line.productId)
        && Number.isInteger(line.quantity) && line.quantity > 0 && line.quantity <= 99
        && typeof line.productName === 'string' && Number.isFinite(line.unitPrice))
        .map((line: CartItem) => ({ ...line, totalPrice: line.unitPrice * line.quantity })) : [];
    } catch { return []; }
  }
}
