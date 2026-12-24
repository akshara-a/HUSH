import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="max-w-4xl mx-auto px-5 sm:px-8 pt-16 sm:pt-24 pb-16">
      <div class="text-center space-y-8 animate-fade-up">
        <p class="text-xs uppercase tracking-[0.28em] text-muted">
          Let it out. Leave it here.
        </p>

        <div class="space-y-4">
          <h1 class="font-serif text-6xl sm:text-8xl tracking-[0.08em] text-ink font-normal leading-none">
            HUSH.
          </h1>
          <p class="font-serif text-2xl sm:text-4xl text-ink-soft font-normal leading-snug max-w-2xl mx-auto italic">
            Some things are easier to write than say.
          </p>
        </div>

        <p class="text-base sm:text-lg text-ink-soft/90 leading-relaxed max-w-xl mx-auto font-light">
          A quiet space for the words you've been holding inside.
          Write freely. Share anonymously. Leave without expectations.
        </p>

        <div class="flex flex-col sm:flex-row items-center justify-center gap-4 pt-4">
          <a
            routerLink="/write"
            class="w-full sm:w-auto px-8 py-3.5 rounded-full bg-ink text-ivory text-sm tracking-wide hover:bg-clay transition-colors">
            Write a Letter
          </a>
          <a
            routerLink="/wall"
            class="w-full sm:w-auto px-8 py-3.5 rounded-full border border-stone bg-paper text-ink text-sm tracking-wide hover:border-clay hover:bg-parchment transition-all">
            Read Anonymous Letters
          </a>
        </div>
      </div>

      <div class="mt-20 sm:mt-28 grid gap-6 sm:grid-cols-3 animate-fade-up-delay">
        <article class="paper-card rounded-2xl p-6 space-y-2.5">
          <p class="text-xs uppercase tracking-[0.18em] text-muted">01</p>
          <h2 class="font-serif text-2xl text-ink">No identity needed</h2>
          <p class="text-sm text-ink-soft leading-relaxed font-light">
            No accounts, no usernames, no profiles. Leave what you carry without attaching your name to it.
          </p>
        </article>

        <article class="paper-card rounded-2xl p-6 space-y-2.5">
          <p class="text-xs uppercase tracking-[0.18em] text-muted">02</p>
          <h2 class="font-serif text-2xl text-ink">No popularity contests</h2>
          <p class="text-sm text-ink-soft leading-relaxed font-light">
            No likes, no counts, no comments. Only quiet acknowledgments like <em>&ldquo;I hear you.&rdquo;</em>
          </p>
        </article>

        <article class="paper-card rounded-2xl p-6 space-y-2.5">
          <p class="text-xs uppercase tracking-[0.18em] text-muted">03</p>
          <h2 class="font-serif text-2xl text-ink">Gone in 48 hours</h2>
          <p class="text-sm text-ink-soft leading-relaxed font-light">
            Every published letter gently dissolves after 48 hours. Screened locally for privacy and care.
          </p>
        </article>
      </div>

      <div class="mt-20 paper-card rounded-2xl p-8 sm:p-10 text-center max-w-2xl mx-auto space-y-3">
        <p class="font-serif text-xl sm:text-2xl text-ink italic leading-relaxed">
          &ldquo;You do not have to perform healing here. You only have to tell the truth for a moment.&rdquo;
        </p>
        <p class="text-xs uppercase tracking-[0.18em] text-muted">
          Protected by local AI safety checks &middot; Nothing sent to external LLMs
        </p>
      </div>
    </section>
  `
})
export class LandingComponent {}
