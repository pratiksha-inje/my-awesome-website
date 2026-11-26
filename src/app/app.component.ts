import { AsyncPipe } from '@angular/common';
import { Component, HostListener, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { map } from 'rxjs';
import { ToastComponent } from './components/toast/toast.component';
import { AuthService } from './services/auth.service';
import { CartService } from './services/cart.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [AsyncPipe, RouterLink, RouterLinkActive, RouterOutlet, ToastComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly user = this.auth.user$;
  readonly cartCount = inject(CartService).items$.pipe(map(items => items.reduce((sum, item) => sum + item.quantity, 0)));
  readonly menuOpen = signal(false);
  readonly offline = signal(typeof navigator !== 'undefined' && !navigator.onLine);

  @HostListener('window:online')
  @HostListener('window:offline')
  updateNetwork(): void { this.offline.set(!navigator.onLine); }

  logout(): void {
    this.auth.logout();
    this.menuOpen.set(false);
    void this.router.navigate(['/products']);
  }
}
