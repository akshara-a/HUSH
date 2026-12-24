import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  GENTLE_REACTIONS,
  LetterSummary,
  ReactionKey,
  THEME_OPTIONS,
  formatThemeLabel
} from '../../core/models/hush.models';
import { LettersApiService } from '../../core/services/letters-api.service';
import { RelativeTimePipe, TimeRemainingPipe } from '../../shared/pipes/time-remaining.pipe';

@Component({
  selector: 'app-anonymous-wall',
  standalone: true,
  imports: [RouterLink, TimeRemainingPipe, RelativeTimePipe],
  template: `
    <section class="max-w-5xl mx-auto px-5 sm:px-8 pt-12 pb-20 animate-fade-up">
      <div class="flex flex-col sm:flex-row sm:items-end justify-between gap-4 mb-10">
        <div class="space-y-2">
          <p class="text-xs uppercase tracking-[0.22em] text-muted">Anonymous wall</p>
          <h1 class="font-serif text-4xl sm:text-5xl text-ink font-normal">
            Words left to rest.
          </h1>
          <p class="text-sm text-ink-soft max-w-xl">
            Every letter here was shared without a name and fades away after 48 hours.
            No likes, no counts — just quiet presence.
          </p>
        </div>

        <a
          routerLink="/write"
          class="self-start sm:self-auto px-6 py-2.5 rounded-full bg-ink text-ivory text-sm hover:bg-clay transition-colors shrink-0">
          Write a Letter
        </a>
      </div>

      <div class="flex flex-wrap gap-2 mb-10" role="tablist" aria-label="Filter letters by theme">
        @for (theme of themes; track theme.value) {
          <button
            type="button"
            role="tab"
            [attr.aria-selected]="activeTheme() === theme.value"
            (click)="selectTheme(theme.value)"
            class="px-4 py-1.5 rounded-full text-xs border transition-all cursor-pointer"
            [class]="activeTheme() === theme.value
              ? 'bg-ink text-ivory border-ink'
              : 'bg-paper text-ink-soft border-linen hover:border-clay'">
            {{ theme.label }}
          </button>
        }
      </div>

      @if (loading() && letters().length === 0) {
        <div class="grid gap-6 md:grid-cols-2">
          @for (item of [1, 2, 3, 4]; track item) {
            <div class="paper-card rounded-2xl p-7 h-56 animate-pulse bg-parchment/50"></div>
          }
        </div>
      }

      @if (error()) {
        <div class="paper-card rounded-2xl p-8 text-center space-y-3">
          <p class="font-serif text-2xl text-ink">The wall is quiet for a moment.</p>
          <p class="text-sm text-ink-soft">{{ error() }}</p>
          <button
            type="button"
            (click)="loadLetters(1, true)"
            class="mt-2 px-5 py-2 rounded-full border border-stone text-sm text-ink hover:bg-parchment cursor-pointer">
            Try again
          </button>
        </div>
      }

      @if (!loading() && !error() && letters().length === 0) {
        <div class="paper-card rounded-2xl p-12 text-center space-y-4">
          <p class="font-serif text-3xl text-ink">No letters are resting in this theme right now.</p>
          <p class="text-sm text-ink-soft max-w-md mx-auto">
            Letters dissolve automatically after 48 hours. You can be the first to leave something quiet here.
          </p>
          <a
            routerLink="/write"
            class="inline-block px-7 py-2.5 rounded-full bg-ink text-ivory text-sm hover:bg-clay transition-colors">
            Write a Letter
          </a>
        </div>
      }

      @if (letters().length > 0) {
        <div class="grid gap-6 md:grid-cols-2">
          @for (letter of letters(); track letter.id) {
            <article class="paper-card paper-card-hover rounded-2xl p-6 sm:p-7 flex flex-col justify-between gap-6">
              <div class="space-y-3">
                <div class="flex items-center justify-between gap-3 text-[11px] uppercase tracking-[0.14em] text-muted">
                  <span>{{ themeLabel(letter.theme) }}</span>
                  <span class="tabular-nums">{{ letter.expiresAtUtc | timeRemaining }}</span>
                </div>

                @if (letter.title) {
                  <h2 class="font-serif text-2xl text-ink leading-snug">
                    <a [routerLink]="['/letters', letter.id]" class="hover:text-clay transition-colors">
                      {{ letter.title }}
                    </a>
                  </h2>
                }

                <p class="text-sm sm:text-[15px] text-ink-soft leading-[1.85] whitespace-pre-line line-clamp-6">
                  {{ letter.content }}
                </p>

                <div class="flex items-center justify-between text-xs text-muted pt-1">
                  <span>{{ letter.publishedAtUtc | relativeTime }}</span>
                  <a
                    [routerLink]="['/letters', letter.id]"
                    class="text-ink-soft underline underline-offset-4 decoration-stone hover:decoration-clay transition-colors">
                    Read quietly
                  </a>
                </div>
              </div>

              <div class="border-t border-linen/70 pt-4 space-y-2.5">
                <div class="flex flex-wrap gap-2">
                  @for (reaction of reactions; track reaction.key) {
                    <button
                      type="button"
                      (click)="sendReaction(letter, reaction.key)"
                      class="px-3 py-1.5 rounded-full text-xs border transition-all cursor-pointer"
                      [class]="isAcknowledged(letter, reaction.key)
                        ? 'bg-sage-soft border-sage/40 text-sage'
                        : 'bg-ivory border-linen text-ink-soft hover:border-clay hover:text-ink'">
                      {{ reaction.label }}
                    </button>
                  }
                </div>
                @if (reactionToast()[letter.id]; as toast) {
                  <p class="text-[11px] text-sage italic">{{ toast }}</p>
                }
              </div>
            </article>
          }
        </div>

        @if (hasMore()) {
          <div class="text-center mt-12">
            <button
              type="button"
              [disabled]="loading()"
              (click)="loadLetters(page() + 1, false)"
              class="px-7 py-2.5 rounded-full border border-stone bg-paper text-sm text-ink hover:border-clay hover:bg-parchment disabled:opacity-50 transition-all cursor-pointer">
              {{ loading() ? 'Loading...' : 'Read more letters' }}
            </button>
          </div>
        }
      }
    </section>
  `
})
export class AnonymousWallComponent implements OnInit {
  private readonly lettersApi = inject(LettersApiService);

  readonly themes = THEME_OPTIONS;
  readonly reactions = GENTLE_REACTIONS;

  readonly activeTheme = signal<string>('all');
  readonly letters = signal<LetterSummary[]>([]);
  readonly page = signal<number>(1);
  readonly hasMore = signal<boolean>(false);
  readonly loading = signal<boolean>(false);
  readonly error = signal<string | null>(null);
  readonly reactionToast = signal<Record<string, string>>({});
  readonly localReactions = signal<Record<string, Set<ReactionKey>>>({});

  ngOnInit(): void {
    this.loadLetters(1, true);
  }

  selectTheme(theme: string): void {
    if (this.activeTheme() === theme) return;
    this.activeTheme.set(theme);
    this.loadLetters(1, true);
  }

  loadLetters(page: number, reset: boolean): void {
    this.loading.set(true);
    this.error.set(null);

    this.lettersApi.getLetters(this.activeTheme(), page, 12).subscribe({
      next: (res) => {
        this.page.set(res.page);
        this.hasMore.set(res.hasMore);
        this.letters.set(reset ? res.items : [...this.letters(), ...res.items]);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load anonymous letters right now. Please try again in a moment.');
        this.loading.set(false);
      }
    });
  }

  isAcknowledged(letter: LetterSummary, key: ReactionKey): boolean {
    const local = this.localReactions()[letter.id];
    return letter.acknowledgedReactions.includes(key) || (local?.has(key) ?? false);
  }

  sendReaction(letter: LetterSummary, key: ReactionKey): void {
    this.lettersApi.addReaction(letter.id, key).subscribe({
      next: (res) => {
        this.localReactions.update((state) => {
          const next = { ...state };
          const set = new Set(next[letter.id] ?? []);
          set.add(key);
          next[letter.id] = set;
          return next;
        });

        this.reactionToast.update((state) => ({
          ...state,
          [letter.id]: res.acknowledgmentMessage
        }));
      },
      error: () => {
        this.reactionToast.update((state) => ({
          ...state,
          [letter.id]: 'Could not leave that note right now.'
        }));
      }
    });
  }

  themeLabel(theme: string | null | undefined): string {
    return formatThemeLabel(theme);
  }
}
