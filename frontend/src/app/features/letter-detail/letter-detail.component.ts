import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  GENTLE_REACTIONS,
  LetterSummary,
  ReactionKey,
  formatThemeLabel
} from '../../core/models/hush.models';
import { LettersApiService } from '../../core/services/letters-api.service';
import { RelativeTimePipe, TimeRemainingPipe } from '../../shared/pipes/time-remaining.pipe';
import { SupportPanelComponent } from '../../shared/components/support-panel/support-panel.component';

@Component({
  selector: 'app-letter-detail',
  standalone: true,
  imports: [RouterLink, TimeRemainingPipe, RelativeTimePipe, SupportPanelComponent],
  template: `
    <section class="max-w-3xl mx-auto px-5 sm:px-8 pt-12 pb-20 animate-fade-up">
      <a
        routerLink="/wall"
        class="inline-flex items-center gap-2 text-xs uppercase tracking-[0.16em] text-muted hover:text-ink transition-colors mb-8">
        &larr; Back to anonymous wall
      </a>

      @if (loading()) {
        <div class="paper-card rounded-2xl p-10 h-64 animate-pulse bg-parchment/50"></div>
      }

      @if (notFound()) {
        <div class="paper-card rounded-2xl p-10 text-center space-y-4">
          <h1 class="font-serif text-3xl text-ink">This letter has quietly faded.</h1>
          <p class="text-sm text-ink-soft">
            It may have reached its 48-hour expiry, or it may have been removed by its author.
          </p>
          <a
            routerLink="/wall"
            class="inline-block px-6 py-2.5 rounded-full bg-ink text-ivory text-sm hover:bg-clay transition-colors">
            Return to the wall
          </a>
        </div>
      }

      @if (letter(); as item) {
        <article class="paper-card rounded-2xl p-7 sm:p-12 space-y-8">
          <div class="flex flex-wrap items-center justify-between gap-3 text-xs uppercase tracking-[0.16em] text-muted">
            <span>{{ themeLabel(item.theme) }}</span>
            <span class="tabular-nums">{{ item.expiresAtUtc | timeRemaining }}</span>
          </div>

          @if (item.title) {
            <h1 class="font-serif text-4xl sm:text-5xl text-ink leading-tight font-normal">
              {{ item.title }}
            </h1>
          }

          <div class="text-base sm:text-lg text-ink-soft leading-[1.95] whitespace-pre-line font-light">
            {{ item.content }}
          </div>

          <div class="border-t border-linen pt-6 space-y-4">
            <p class="text-xs text-muted">
              Left {{ item.publishedAtUtc | relativeTime }} &middot; No likes, no comments. Leave a gentle note if you wish.
            </p>
            <div class="flex flex-wrap gap-2.5">
              @for (reaction of reactions; track reaction.key) {
                <button
                  type="button"
                  (click)="sendReaction(item, reaction.key)"
                  class="px-4 py-2 rounded-full text-xs border transition-all cursor-pointer"
                  [class]="isAcknowledged(item, reaction.key)
                    ? 'bg-sage-soft border-sage/40 text-sage'
                    : 'bg-ivory border-linen text-ink-soft hover:border-clay hover:text-ink'">
                  {{ reaction.label }}
                </button>
              }
            </div>
            @if (feedback()) {
              <p class="text-xs text-sage italic">{{ feedback() }}</p>
            }
          </div>

          @if (canDelete()) {
            <div class="border-t border-linen pt-5 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
              <p class="text-xs text-muted">
                You wrote this letter on this browser. You can remove it early at any time.
              </p>
              <button
                type="button"
                [disabled]="deleting()"
                (click)="deleteOwnLetter(item.id)"
                class="self-start sm:self-auto px-4 py-1.5 rounded-full border border-clay/40 text-xs text-clay hover:bg-clay-soft transition-colors cursor-pointer">
                {{ deleting() ? 'Removing...' : 'Remove my letter' }}
              </button>
            </div>
          }
        </article>

        @if (item.supportRecommended) {
          <div class="mt-8">
            <app-support-panel [supportType]="item.supportType" />
          </div>
        }
      }
    </section>
  `
})
export class LetterDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly lettersApi = inject(LettersApiService);

  readonly reactions = GENTLE_REACTIONS;
  readonly letter = signal<LetterSummary | null>(null);
  readonly loading = signal<boolean>(true);
  readonly notFound = signal<boolean>(false);
  readonly deleting = signal<boolean>(false);
  readonly feedback = signal<string | null>(null);
  readonly localReactions = signal<Set<ReactionKey>>(new Set());
  readonly canDelete = signal<boolean>(false);

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.loading.set(false);
      this.notFound.set(true);
      return;
    }

    this.canDelete.set(!!this.lettersApi.getDeletionToken(id));

    this.lettersApi.getLetterById(id).subscribe({
      next: (data) => {
        this.letter.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.notFound.set(true);
        this.loading.set(false);
      }
    });
  }

  isAcknowledged(letter: LetterSummary, key: ReactionKey): boolean {
    return letter.acknowledgedReactions.includes(key) || this.localReactions().has(key);
  }

  sendReaction(letter: LetterSummary, key: ReactionKey): void {
    this.lettersApi.addReaction(letter.id, key).subscribe({
      next: (res) => {
        this.localReactions.update((set) => {
          const next = new Set(set);
          next.add(key);
          return next;
        });
        this.feedback.set(res.acknowledgmentMessage);
      },
      error: () => {
        this.feedback.set('Could not leave that note right now.');
      }
    });
  }

  deleteOwnLetter(letterId: string): void {
    const token = this.lettersApi.getDeletionToken(letterId);
    if (!token) return;

    this.deleting.set(true);
    this.lettersApi.deleteLetter(letterId, token).subscribe({
      next: () => {
        this.lettersApi.removeDeletionToken(letterId);
        void this.router.navigate(['/wall']);
      },
      error: () => {
        this.deleting.set(false);
        this.feedback.set('Could not remove this letter. It may have already expired.');
      }
    });
  }

  themeLabel(theme: string | null | undefined): string {
    return formatThemeLabel(theme);
  }
}
