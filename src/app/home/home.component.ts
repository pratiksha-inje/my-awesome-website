import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="bg-paper px-6 py-24 text-ink lg:px-8 lg:py-32">
      <div class="mx-auto max-w-7xl">
        <p class="font-display text-sm font-bold uppercase tracking-[.25em] text-coral">Everyday essentials, thoughtfully chosen</p>
        <h1 class="mt-6 max-w-5xl font-display text-6xl font-bold leading-none sm:text-8xl">Make every day <span class="text-coral">better.</span></h1>
        <p class="mt-8 max-w-xl text-lg leading-8 text-ink/65">UrbanMart brings useful products, clear service, and a simpler way to shop online.</p>
        <a routerLink="/contact" class="mt-10 inline-block rounded-full bg-ink px-7 py-3 font-bold text-paper transition hover:bg-coral hover:text-ink">Start a conversation →</a>
      </div>
    </section>
  `
})
export class HomeComponent {}
