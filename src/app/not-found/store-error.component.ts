import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  standalone: true,
  imports: [RouterLink],
  template: `<section class="store-wrap"><h1>Something went wrong</h1><p>The store is temporarily unavailable.</p><a routerLink="/products">Back to products</a></section>`
})
export class StoreErrorComponent {}
