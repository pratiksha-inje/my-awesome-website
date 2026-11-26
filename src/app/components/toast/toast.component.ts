import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { ToastService } from '../../services/toast.service';

@Component({
  selector: 'app-toast',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="toast-container" aria-live="polite" aria-atomic="true">
      <div
        *ngFor="let toast of toasts"
        class="toast toast-{{ toast.type }}"
        role="status"
      >
        {{ toast.message }}
      </div>
    </div>
  `,
  styles: [
    `
      .toast-container {
        position: fixed;
        top: 20px;
        right: 20px;
        z-index: 2000;
        display: flex;
        flex-direction: column;
        gap: 10px;
        pointer-events: none;
      }

      .toast {
        min-width: 240px;
        max-width: 340px;
        padding: 12px 16px;
        border-radius: 12px;
        color: #fff;
        font-weight: 600;
        box-shadow: 0 18px 30px rgba(15, 23, 42, 0.25);
        pointer-events: auto;
        animation: fadeIn 0.2s ease;
      }

      .toast-success { background: #16a34a; }
      .toast-info { background: #2563eb; }
      .toast-warning { background: #f59e0b; }
      .toast-error { background: #dc2626; }

      @keyframes fadeIn {
        from { opacity: 0; transform: translateY(-6px); }
        to { opacity: 1; transform: translateY(0); }
      }
    `
  ]
})
export class ToastComponent {
  toasts: Array<{ id: number; message: string; type: 'success' | 'info' | 'warning' | 'error' }> = [];

  constructor(private readonly toastService: ToastService) {
    this.toastService.toasts$.subscribe((value) => {
      this.toasts = value;
    });
  }
}
