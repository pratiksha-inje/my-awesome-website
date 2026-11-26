import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

export interface ToastItem {
  id: number;
  message: string;
  type: 'success' | 'info' | 'warning' | 'error';
}

@Injectable({
  providedIn: 'root'
})
export class ToastService {
  private readonly toastsSubject = new BehaviorSubject<ToastItem[]>([]);
  readonly toasts$ = this.toastsSubject.asObservable();

  show(message: string, type: ToastItem['type'] = 'success'): void {
    const nextId = Date.now() + Math.random();
    const current = this.toastsSubject.value;
    this.toastsSubject.next([...current, { id: nextId, message, type }]);

    setTimeout(() => this.remove(nextId), 3000);
  }

  remove(id: number): void {
    const filtered = this.toastsSubject.value.filter((toast) => toast.id !== id);
    this.toastsSubject.next(filtered);
  }
}
