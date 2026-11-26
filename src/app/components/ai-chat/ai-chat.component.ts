import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';

declare global {
  interface Window {
    Razorpay?: any;
  }
}

@Component({
  selector: 'app-ai-chat',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="fixed bottom-5 right-5 z-50 w-[420px] max-w-[calc(100vw-1.5rem)] rounded-3xl border border-slate-200 bg-white shadow-2xl">
      <div class="flex items-center justify-between rounded-t-3xl bg-slate-900 px-4 py-3 text-white">
        <div>
          <div class="text-sm font-semibold">UrbanMart Flow</div>
          <div class="text-[10px] text-slate-300">OTP → Payment → Gemini</div>
        </div>
      </div>

      <div class="p-4">
        <div *ngIf="error" class="mb-3 rounded-xl border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {{ error }}
        </div>

        <div *ngIf="currentStep === 'login'">
          <h3 class="mb-3 text-lg font-semibold text-slate-800">Step 1: Login</h3>

          <label class="mb-1 block text-sm font-medium text-slate-700">Email</label>
          <input
            type="email"
            [(ngModel)]="email"
            class="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-emerald-500"
            placeholder="Enter your email"
          />

          <button
            type="button"
            class="mt-3 w-full rounded-xl bg-emerald-600 px-4 py-2.5 text-sm font-semibold text-white disabled:cursor-not-allowed disabled:opacity-60"
            [disabled]="loading || !email.trim()"
            (click)="sendOtp()"
          >
            {{ loading ? 'Sending OTP...' : 'Send OTP' }}
          </button>

          <div *ngIf="otpSent" class="mt-4">
            <label class="mb-1 block text-sm font-medium text-slate-700">OTP</label>
            <input
              type="text"
              [(ngModel)]="otp"
              maxlength="6"
              class="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-emerald-500"
              placeholder="Enter 6-digit OTP"
            />

            <button
              type="button"
              class="mt-3 w-full rounded-xl bg-slate-900 px-4 py-2.5 text-sm font-semibold text-white disabled:cursor-not-allowed disabled:opacity-60"
              [disabled]="loading || !otp.trim()"
              (click)="verifyOtp()"
            >
              {{ loading ? 'Verifying...' : 'Verify OTP' }}
            </button>
          </div>
        </div>

        <div *ngIf="currentStep === 'payment'">
          <h3 class="mb-3 text-lg font-semibold text-slate-800">Step 2: Payment</h3>
          <p class="mb-3 text-sm text-slate-600">Your OTP has been verified successfully.</p>

          <div class="mb-4 rounded-2xl border border-slate-200 bg-slate-50 p-3 text-sm text-slate-700">
            <div class="mb-2 flex items-center justify-between">
              <span>Product</span>
              <strong>UrbanMart AI Access</strong>
            </div>
            <div class="mb-2 flex items-center justify-between">
              <span>Base</span>
              <strong>₹499</strong>
            </div>
            <div class="mb-2 flex items-center justify-between">
              <span>GST (18%)</span>
              <strong>₹89.82</strong>
            </div>
            <div class="flex items-center justify-between border-t border-slate-200 pt-2 text-base font-bold text-slate-900">
              <span>Total</span>
              <span>₹588.82</span>
            </div>
          </div>

          <button
            type="button"
            class="w-full rounded-xl bg-emerald-600 px-4 py-2.5 text-sm font-semibold text-white disabled:cursor-not-allowed disabled:opacity-60"
            [disabled]="loading"
            (click)="processPayment()"
          >
            {{ loading ? 'Processing...' : 'Pay with Razorpay' }}
          </button>
        </div>

        <div *ngIf="currentStep === 'chat'">
          <h3 class="mb-3 text-lg font-semibold text-slate-800">Step 3: AI Chat</h3>

          <div class="mb-3 rounded-xl border border-emerald-200 bg-emerald-50 px-3 py-2 text-sm text-emerald-700">
            Payment successful. Transaction ID: <strong>{{ transactionId }}</strong>
          </div>

          <div *ngIf="savedOrderId" class="mb-3 rounded-xl border border-blue-200 bg-blue-50 px-3 py-2 text-sm text-blue-700">
            Order saved in database. Order ID: <strong>{{ savedOrderId }}</strong>
          </div>

          <textarea
            [(ngModel)]="userPrompt"
            rows="3"
            class="w-full resize-none rounded-xl border border-slate-300 p-3 text-sm text-slate-700 outline-none focus:border-emerald-500"
            placeholder="Ask me about your profile or account..."
          ></textarea>

          <button
            type="button"
            class="mt-3 w-full rounded-xl bg-emerald-600 px-4 py-2.5 text-sm font-semibold text-white disabled:cursor-not-allowed disabled:opacity-60"
            [disabled]="aiLoading || !userPrompt.trim()"
            (click)="askGemini()"
          >
            {{ aiLoading ? 'Thinking...' : 'Send' }}
          </button>

          <div *ngIf="aiReply" class="mt-4 rounded-xl border border-slate-200 bg-slate-50 p-3 text-sm leading-6 text-slate-700">
            <strong class="block mb-2 text-slate-800">AI Reply</strong>
            {{ aiReply }}
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [':host { display: block; }']
})
export class AiChatComponent {
  currentStep: 'login' | 'payment' | 'chat' = 'login';
  email = '';
  otp = '';
  userPrompt = '';
  transactionId = '';
  savedOrderId = 0;
  otpSent = false;
  aiReply = '';
  loading = false;
  aiLoading = false;
  error = '';

  constructor(private readonly http: HttpClient) {}

  sendOtp(): void {
    const email = this.email.trim();
    if (!email) {
      this.error = 'Please enter a valid email.';
      return;
    }

    this.loading = true;
    this.error = '';

    this.http.post<{ success: boolean; message?: string; otp?: string }>('http://localhost:3000/api/send-otp', { email }).subscribe({
      next: (response) => {
        this.loading = false;
        if (response.success) {
          this.otpSent = true;
          this.error = '';
          this.otp = '';
        } else {
          this.error = response.message || 'Unable to send OTP.';
        }
      },
      error: (err) => {
        this.loading = false;
        this.error = err?.error?.message || 'Failed to send OTP.';
      }
    });
  }

  verifyOtp(): void {
    const otp = this.otp.trim();

    if (!otp) {
      this.error = 'Please enter the OTP.';
      return;
    }

    this.loading = true;
    this.error = '';

    this.http.post<{ success: boolean; message?: string }>('http://localhost:3000/api/verify-otp', {
      email: this.email,
      otp
    }).subscribe({
      next: (response) => {
        this.loading = false;
        if (response.success) {
          this.currentStep = 'payment';
        } else {
          this.error = response.message || 'OTP verification failed.';
        }
      },
      error: (err) => {
        this.loading = false;
        this.error = err?.error?.message || 'OTP verification failed.';
      }
    });
  }

  private loadRazorpayScript(): Promise<boolean> {
    return new Promise((resolve) => {
      if (window.Razorpay) {
        resolve(true);
        return;
      }

      const script = document.createElement('script');
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      script.onload = () => resolve(Boolean(window.Razorpay));
      script.onerror = () => resolve(false);
      document.body.appendChild(script);
    });
  }

  async processPayment(): Promise<void> {
    this.loading = true;
    this.error = '';

    try {
      const response = await this.http.post<{
        success: boolean;
        orderId?: string;
        amount?: number;
        currency?: string;
        keyId?: string;
        productName?: string;
        basePrice?: number;
        gst?: number;
        totalAmount?: number;
        message?: string;
      }>('http://localhost:3000/api/create-razorpay-order', {
        userId: 1,
        productName: 'UrbanMart AI Access',
        basePrice: 499,
        gst: 89.82,
        totalAmount: 588.82
      }).toPromise();

      if (!response?.success || !response.orderId) {
        this.loading = false;
        this.error = response?.message || 'Unable to create Razorpay order.';
        return;
      }

      const isLoaded = await this.loadRazorpayScript();
      if (!isLoaded || !window.Razorpay) {
        this.loading = false;
        this.error = 'Unable to load Razorpay Checkout.';
        return;
      }

      const options = {
        key: response.keyId,
        amount: response.amount,
        currency: response.currency || 'INR',
        name: 'UrbanMart',
        description: 'UrbanMart AI Access',
        order_id: response.orderId,
        handler: async (paymentResponse: any) => {
          try {
            const verification = await this.http.post<{ success: boolean; paymentId?: string; message?: string }>('http://localhost:3000/api/verify-payment', {
              razorpay_order_id: paymentResponse.razorpay_order_id,
              razorpay_payment_id: paymentResponse.razorpay_payment_id,
              razorpay_signature: paymentResponse.razorpay_signature
            }).toPromise();

            if (verification?.success) {
              this.transactionId = verification.paymentId || paymentResponse.razorpay_payment_id;

              const saveResponse = await this.http.post<{ success: boolean; orderId?: number; message?: string }>('http://localhost:3000/api/save-payment-record', {
                email: this.email,
                razorpayPaymentId: paymentResponse.razorpay_payment_id,
                amount: 588.82,
                status: 'Paid',
                createdDate: new Date().toISOString()
              }).toPromise();

              if (saveResponse?.success) {
                this.savedOrderId = saveResponse.orderId ?? 0;
              } else {
                this.error = saveResponse?.message || 'Payment verified, but order save failed.';
              }

              this.currentStep = 'chat';
              this.loading = false;
              return;
            }

            this.loading = false;
            this.error = verification?.message || 'Payment verification failed.';
          } catch (verifyError: any) {
            this.loading = false;
            this.error = verifyError?.error?.message || 'Payment verification failed.';
          }
        },
        prefill: {
          name: this.email.split('@')[0],
          email: this.email
        },
        notes: {
          product: 'UrbanMart AI Access',
          basePrice: '499',
          gst: '89.82',
          totalAmount: '588.82'
        },
        theme: {
          color: '#10b981'
        },
        modal: {
          ondismiss: () => {
            this.loading = false;
            this.error = 'Payment cancelled by user.';
          }
        }
      };

      const razorpay = new window.Razorpay(options);
      razorpay.on('payment.failed', (failure: any) => {
        this.loading = false;
        this.error = failure?.error?.description || 'Payment failed.';
      });
      razorpay.open();
    } catch (err: any) {
      this.loading = false;
      this.error = err?.error?.message || 'Payment failed.';
    }
  }

  askGemini(): void {
    const prompt = this.userPrompt.trim();
    if (!prompt) {
      this.error = 'Please enter a prompt.';
      return;
    }

    this.aiLoading = true;
    this.error = '';
    this.aiReply = '';

    this.http.post<{ reply: string }>('http://localhost:3000/api/ask-gemini', {
      userId: 1,
      userPrompt: prompt
    }).subscribe({
      next: (response) => {
        this.aiLoading = false;
        this.aiReply = response.reply;
      },
      error: (err) => {
        this.aiLoading = false;
        this.error = err?.error?.message || 'Gemini request failed.';
      }
    });
  }
}
