import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-footer',
  standalone: true,
  imports: [RouterLink],
  template: `
    <footer class="w-full border-t border-linen/60 mt-20">
      <div class="max-w-5xl mx-auto px-5 sm:px-8 py-10 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-6 text-xs text-muted">
        <div class="space-y-1.5 max-w-md">
          <p class="font-serif text-base tracking-[0.14em] text-ink-soft">HUSH.</p>
          <p class="leading-relaxed">
            No accounts, no likes, no comments. Published letters dissolve automatically after 48 hours.
            AI safety checks run locally.
          </p>
        </div>

        <div class="flex flex-wrap items-center gap-x-6 gap-y-2">
          <a routerLink="/write" class="hover:text-ink transition-colors">Write a letter</a>
          <a routerLink="/wall" class="hover:text-ink transition-colors">Anonymous wall</a>
          <a routerLink="/companion" class="hover:text-ink transition-colors">Quiet chat</a>
        </div>
      </div>
    </footer>
  `
})
export class FooterComponent {}
