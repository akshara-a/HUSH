import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import {
  LetterMood,
  MOOD_OPTIONS,
  THEME_OPTIONS
} from '../../core/models/hush.models';
import { LettersApiService } from '../../core/services/letters-api.service';

@Component({
  selector: 'app-writing-room',
  standalone: true,
  imports: [FormsModule],
  template: `
    <section class="max-w-3xl mx-auto px-5 sm:px-8 pt-12 pb-20 animate-fade-up">
      <div class="space-y-2 mb-8">
        <p class="text-xs uppercase tracking-[0.22em] text-muted">Writing room</p>
        <h1 class="font-serif text-4xl sm:text-5xl text-ink font-normal">
          Write what you've been holding.
        </h1>
        <p class="text-sm text-ink-soft leading-relaxed max-w-xl">
          Take your time. There is no name field, no email, and no audience waiting to judge you.
        </p>
      </div>

      <form (ngSubmit)="requestConfirmation()" class="paper-card rounded-2xl p-6 sm:p-10 space-y-7">
        <div class="space-y-2">
          <label for="letter-title" class="block text-xs uppercase tracking-[0.16em] text-muted">
            Optional title
          </label>
          <input
            id="letter-title"
            name="title"
            type="text"
            maxlength="120"
            [(ngModel)]="title"
            placeholder="A quiet note, or leave this blank"
            class="w-full bg-transparent border-b border-linen py-2.5 font-serif text-2xl text-ink placeholder:text-stone focus:outline-none focus:border-clay transition-colors" />
        </div>

        <div class="space-y-2">
          <div class="flex items-center justify-between">
            <label for="letter-content" class="text-xs uppercase tracking-[0.16em] text-muted">
              Your letter
            </label>
            <span
              class="text-xs tabular-nums"
              [class]="content.length > maxChars - 200 ? 'text-clay' : 'text-muted'">
              {{ content.length }} / {{ maxChars }}
            </span>
          </div>
          <textarea
            id="letter-content"
            name="content"
            rows="11"
            [maxlength]="maxChars"
            [(ngModel)]="content"
            placeholder="Start anywhere. No one needs it to sound neat..."
            class="w-full rounded-xl bg-ivory/60 border border-linen/80 p-4 sm:p-5 text-base text-ink leading-[1.8] placeholder:text-stone/90 focus:outline-none focus:border-clay focus:bg-paper transition-all resize-y"></textarea>
          @if (validationError()) {
            <p class="text-xs text-clay pt-1" role="alert">{{ validationError() }}</p>
          }
        </div>

        <div class="space-y-3">
          <p class="text-xs uppercase tracking-[0.16em] text-muted">Optional mood</p>
          <div class="flex flex-wrap gap-2">
            @for (option of moods; track option.value) {
              <button
                type="button"
                (click)="toggleMood(option.value)"
                class="px-3.5 py-1.5 rounded-full text-xs border transition-all cursor-pointer"
                [class]="selectedMood() === option.value
                  ? 'bg-ink text-ivory border-ink'
                  : 'bg-paper text-ink-soft border-linen hover:border-clay'"
                [attr.aria-pressed]="selectedMood() === option.value">
                {{ option.label }}
              </button>
            }
          </div>
        </div>

        <div class="space-y-2">
          <label for="letter-theme" class="block text-xs uppercase tracking-[0.16em] text-muted">
            Optional theme (for wall filtering)
          </label>
          <select
            id="letter-theme"
            name="theme"
            [(ngModel)]="selectedTheme"
            class="w-full sm:w-64 rounded-lg border border-linen bg-paper px-3 py-2 text-sm text-ink focus:outline-none focus:border-clay">
            <option value="">Let HUSH match your mood</option>
            @for (theme of themes; track theme.value) {
              <option [value]="theme.value">{{ theme.label }}</option>
            }
          </select>
        </div>

        <div class="rounded-xl bg-parchment/70 border border-linen/80 p-4 text-xs text-ink-soft leading-relaxed space-y-1.5">
          <p class="font-medium text-ink">Before you let go — privacy &amp; safety</p>
          <ul class="list-disc pl-4 space-y-1">
            <li>Please avoid sharing real names, phone numbers, emails, or addresses. Detected personal details are redacted and held off the public wall.</li>
            <li>Every letter is reviewed locally by our AI safety guardian (never sent to external cloud LLMs).</li>
            <li>Approved letters appear anonymously and disappear automatically after <strong>48 hours</strong>.</li>
            <li>No registration is required, though like any web service, basic infrastructure may process technical metadata (such as transient rate-limiting).</li>
          </ul>
        </div>

        @if (submitError()) {
          <div class="rounded-xl border border-clay/40 bg-clay-soft p-4 text-sm text-clay" role="alert">
            {{ submitError() }}
          </div>
        }

        <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4 pt-2">
          <p class="text-xs text-muted">
            Ordinary sadness, grief, anxiety, and frustration are welcome here.
          </p>
          <button
            type="submit"
            [disabled]="submitting()"
            class="px-8 py-3 rounded-full bg-ink text-ivory text-sm tracking-wide hover:bg-clay disabled:opacity-50 disabled:cursor-not-allowed transition-colors cursor-pointer shrink-0">
            {{ submitting() ? 'Checking gently...' : 'Review & Let Go' }}
          </button>
        </div>
      </form>
    </section>

    @if (showConfirm()) {
      <div
        class="fixed inset-0 z-50 bg-ink/35 backdrop-blur-[2px] flex items-center justify-center p-5"
        role="dialog"
        aria-modal="true"
        aria-labelledby="confirm-title">
        <div class="paper-card rounded-2xl max-w-md w-full p-7 space-y-5 animate-fade-up">
          <div class="space-y-2">
            <p class="text-xs uppercase tracking-[0.18em] text-muted">One quiet moment</p>
            <h2 id="confirm-title" class="font-serif text-3xl text-ink">
              Ready to leave these words here?
            </h2>
            <p class="text-sm text-ink-soft leading-relaxed">
              Your letter will be checked locally for privacy and safety. If approved, it will rest on the anonymous wall for 48 hours and then disappear automatically.
            </p>
          </div>

          <div class="flex items-center justify-end gap-3 pt-2">
            <button
              type="button"
              (click)="showConfirm.set(false)"
              [disabled]="submitting()"
              class="px-5 py-2.5 rounded-full border border-stone text-sm text-ink-soft hover:bg-parchment transition-colors cursor-pointer">
              Keep writing
            </button>
            <button
              type="button"
              (click)="confirmAndSubmit()"
              [disabled]="submitting()"
              class="px-6 py-2.5 rounded-full bg-ink text-ivory text-sm hover:bg-clay disabled:opacity-50 transition-colors cursor-pointer">
              {{ submitting() ? 'Sending...' : 'Yes, let it go' }}
            </button>
          </div>
        </div>
      </div>
    }
  `
})
export class WritingRoomComponent {
  private readonly lettersApi = inject(LettersApiService);
  private readonly router = inject(Router);

  readonly maxChars = 4000;
  readonly minChars = 10;
  readonly moods = MOOD_OPTIONS;
  readonly themes = THEME_OPTIONS.filter((t) => t.value !== 'all');

  title = '';
  content = '';
  selectedTheme = '';

  readonly selectedMood = signal<LetterMood | null>(null);
  readonly validationError = signal<string | null>(null);
  readonly submitError = signal<string | null>(null);
  readonly showConfirm = signal<boolean>(false);
  readonly submitting = signal<boolean>(false);

  toggleMood(mood: LetterMood): void {
    this.selectedMood.update((current) => (current === mood ? null : mood));
  }

  requestConfirmation(): void {
    this.validationError.set(null);
    this.submitError.set(null);

    const trimmed = this.content.trim();
    if (trimmed.length < this.minChars) {
      this.validationError.set(`Please share at least ${this.minChars} characters before sending.`);
      return;
    }

    if (trimmed.length > this.maxChars) {
      this.validationError.set(`Letters are limited to ${this.maxChars} characters.`);
      return;
    }

    this.showConfirm.set(true);
  }

  confirmAndSubmit(): void {
    this.submitting.set(true);
    this.submitError.set(null);

    this.lettersApi.submitLetter({
      title: this.title.trim() || null,
      content: this.content.trim(),
      mood: this.selectedMood(),
      theme: this.selectedTheme || null
    }).subscribe({
      next: (response) => {
        this.submitting.set(false);
        this.showConfirm.set(false);
        this.lettersApi.setLastSubmission(response);
        void this.router.navigate(['/let-it-go']);
      },
      error: (err) => {
        this.submitting.set(false);
        this.showConfirm.set(false);
        const detail = err?.error?.detail
          ?? (err?.status === 429
            ? 'Please pause for a moment before submitting another letter.'
            : 'We could not reach the HUSH sanctuary right now. Your words are still right here.');
        this.submitError.set(detail);
      }
    });
  }
}
