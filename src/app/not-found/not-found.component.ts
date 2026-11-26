import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  standalone: true,
  imports: [RouterLink],
  template: `<section class="grid min-h-[70vh] place-items-center bg-paper px-6 py-24 text-center text-ink"><div><p class="font-display text-sm font-bold uppercase tracking-[.3em] text-coral">Signal lost</p><h1 class="mt-5 font-display text-8xl font-bold">404</h1><p class="mx-auto mt-5 max-w-md text-lg text-ink/60">This page drifted beyond the map. Let us get you back to solid ground.</p><a routerLink="/" class="mt-8 inline-block rounded-full bg-ink px-6 py-3 font-bold text-paper transition hover:bg-coral hover:text-ink">Back home →</a></div></section>`
})
export class NotFoundComponent {}
