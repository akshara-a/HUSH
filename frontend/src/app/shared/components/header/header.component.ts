import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  template: `
    <header class="w-full border-b border-linen/60 bg-ivory/85 backdrop-blur-sm sticky top-0 z-30">
      <div class="max-w-5xl mx-auto px-5 sm:px-8 h-16 flex items-center justify-between">
        <a
          routerLink="/"
          class="font-serif text-2xl tracking-[0.18em] text-ink font-medium hover:text-clay transition-colors"
          aria-label="HUSH home">
          HUSH.
        </a>

        <nav class="flex items-center gap-5 sm:gap-6 text-sm text-ink-soft" aria-label="Primary navigation">
          <a
            routerLink="/wall"
            routerLinkActive="text-ink font-medium"
            class="hover:text-ink transition-colors">
            Read
          </a>
          <a
            routerLink="/companion"
            routerLinkActive="text-ink font-medium"
            class="hover:text-ink transition-colors">
            Quiet Chat
          </a>
          <a
            routerLink="/write"
            routerLinkActive="text-ink font-medium"
            class="px-4 py-1.5 rounded-full border border-stone bg-paper text-ink hover:border-clay hover:bg-parchment transition-all">
            Write a Letter
          </a>
        </nav>
      </div>
    </header>
  `
})
export class HeaderComponent {}
