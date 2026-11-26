import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';

import { ToastService } from './toast.service';

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private connection: signalR.HubConnection | null = null;

  constructor(private readonly toastService: ToastService) {}

  start(): void {
    if (typeof window === 'undefined') {
      return;
    }

    const hubUrl = 'https://localhost:7013/notificationHub';

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl, {
        withCredentials: true,
        transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect()
      .build();

    this.connection
      .start()
      .then(() => {
        this.toastService.show('Live notifications connected.', 'info');
      })
      .catch(() => {
        this.toastService.show('Live notifications are unavailable right now.', 'warning');
      });

    this.connection.on('ReceiveNotification', (message: string) => {
      this.toastService.show(message, 'info');
    });
  }
}
