import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';

export interface DeliveryAddress { recipient: string; address: string; city: string; postalCode: string; placeOfSupply?: string; }
export interface PaymentOrder { orderId: string; amount: number; currency: string; keyId: string; }
export interface PaymentProof { razorpay_order_id: string; razorpay_payment_id: string; razorpay_signature: string; }
export interface OrderView {
  id: number; totalAmount: number; status: string; createdAt: string;
  items: { productId: number; name: string; quantity: number; unitPrice: number }[];
}
export interface AccountCart {
  items: { id: number; name: string; quantity: number; price: number; stock: number }[];
  subtotal: number;
}

interface RazorpayOptions {
  key: string; order_id: string; amount: number; currency: string; name: string;
  prefill: { email?: string };
  handler: (proof: PaymentProof) => void;
  modal: { ondismiss: () => void };
}
interface RazorpayWidget { open(): void; on(event: 'payment.failed', callback: () => void): void; }
type RazorpayConstructor = new (options: RazorpayOptions) => RazorpayWidget;

@Injectable({ providedIn: 'root' })
export class PaymentService {
  private razorpayScript?: Promise<RazorpayConstructor>;
  constructor(private readonly http: HttpClient) {}

  cart() { return this.http.get<AccountCart>('/api/cart'); }
  setItem(productId: number, quantity: number) {
    return this.http.post<AccountCart>('/api/cart/items', { productId, quantity });
  }
  removeItem(productId: number) { return this.http.delete<AccountCart>('/api/cart/items/' + productId); }
  createOrder(address: DeliveryAddress) {
    return this.http.post<PaymentOrder>('/api/payments/create-order', address);
  }
  verifyPayment(proof: PaymentProof) {
    return this.http.post<OrderView>('/api/payments/verify', {
      razorpayOrderId: proof.razorpay_order_id,
      razorpayPaymentId: proof.razorpay_payment_id,
      razorpaySignature: proof.razorpay_signature
    });
  }
  orders() { return this.http.get<OrderView[]>('/api/orders'); }
  order(id: string) { return this.http.get<OrderView>('/api/orders/' + encodeURIComponent(id)); }

  async openCheckout(order: PaymentOrder, email?: string): Promise<PaymentProof> {
    const Razorpay = await this.loadRazorpay();
    return new Promise((resolve, reject) => {
      const checkout = new Razorpay({
        key: order.keyId, order_id: order.orderId, amount: order.amount, currency: order.currency,
        name: 'UrbanMart', prefill: { email }, handler: resolve,
        modal: { ondismiss: () => reject(new Error('Payment window closed.')) }
      });
      checkout.on('payment.failed', () => reject(new Error('Payment failed.')));
      checkout.open();
    });
  }

  private loadRazorpay(): Promise<RazorpayConstructor> {
    const view = window as Window & { Razorpay?: RazorpayConstructor };
    if (view.Razorpay) return Promise.resolve(view.Razorpay);
    this.razorpayScript ??= new Promise<RazorpayConstructor>((resolve, reject) => {
      const script = document.createElement('script');
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      const fail = () => {
        script.remove();
        this.razorpayScript = undefined;
        reject(new Error('Could not load Razorpay Checkout.'));
      };
      script.onload = () => view.Razorpay ? resolve(view.Razorpay) : fail();
      script.onerror = fail;
      document.head.append(script);
    });
    return this.razorpayScript;
  }
}
