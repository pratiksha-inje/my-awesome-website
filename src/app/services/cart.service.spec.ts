import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { CartService } from './cart.service';
import { Product } from '../models/product.model';

describe('CartService', () => {
  let service: CartService;
  const product: Product = {
    id: 1,
    name: 'Everyday Tee',
    description: 'A comfortable tee',
    price: 25,
    stock: 10,
    imageUrl: ''
  };

  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient()] });
    service = TestBed.inject(CartService);
  });

  it('adds an item and increases quantity for a duplicate product', () => {
    service.addToCart(product);
    service.addToCart(product);

    expect(service.getCartItems().length).toBe(1);
    expect(service.getCartItems()[0].quantity).toBe(2);
    expect(service.cartCount()).toBe(2);
  });

  it('removes an item and clears the cart', () => {
    service.addToCart(product);
    service.removeFromCart(product.id);
    expect(service.getCartItems()).toEqual([]);

    service.addToCart(product);
    service.clearCart();
    expect(service.getCartItems()).toEqual([]);
  });

  it('calculates the total price', () => {
    service.addToCart(product);
    service.updateQuantity(product.id, 3);

    expect(service.getCartSummary().totalAmount).toBe(75);
  });
});
