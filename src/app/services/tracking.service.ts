import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';

@Injectable()
export class TrackingService {
  private readonly guestKey = 'urbanmart-guest-id';
  private readonly apiUrl = 'https://localhost:7013/api/tracking/cart';

  constructor(private readonly http: HttpClient) {}

  record(action: string, productId?: number, quantity?: number): void {
    const guestId = this.getGuestId();
    this.http.post(this.apiUrl, { action, productId, quantity, guestId }).subscribe({ error: () => undefined });
  }

  private getGuestId(): string {
    if (typeof localStorage === 'undefined') {
      return 'server-rendered';
    }

    let guestId = localStorage.getItem(this.guestKey);
    if (!guestId) {
      guestId = crypto.randomUUID();
      localStorage.setItem(this.guestKey, guestId);
    }

    return guestId;
  }
}
