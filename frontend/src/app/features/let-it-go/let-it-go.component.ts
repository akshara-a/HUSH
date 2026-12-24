import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SubmitLetterResponse } from '../../core/models/hush.models';
import { LettersApiService } from '../../core/services/letters-api.service';
import { SupportPanelComponent } from '../../shared/components/support-panel/support-panel.component';

@Component({
  selector: 'app-let-it-go',
  standalone: true,
  imports: [RouterLink, SupportPanelComponent],
  template: `
    <section class="max-w-3xl mx-auto px-5 sm:px-8 pt-16 pb-20 space-y-8 animate-fade-up">
      <div class="paper-card rounded-2xl p-8 sm:p-12 text-center space-y-5">
        <p class="text-xs uppercase tracking-[0.22em] text-muted">
          @if (submission()?.outcome === 'published') {
            Let it go
          } @else if (submission()?.outcome === 'held') {
            Held with care
          } @else if (submission()?.outcome === 'rejected') {
            Kept off the public wall
          } @else {
            Let it go
          }
        </p>

        <h1 class="font-serif text-4xl sm:text-5xl text-ink font-normal leading-snug">
          @if (submission()?.outcome === 'rejected') {
            Thank you for pausing here.
          } @else {
            Your words have found a place to rest.
          }
        </h1>

        <p class="text-base text-ink-soft leading-relaxed max-w-xl mx-auto">
          @if (submission(); as result) {
            {{ result.message }}
          } @else {
            Everything you needed to release can stay behind you now.
          }
        </p>

        @if (submission()?.piiRedacted) {
          <div class="rounded-xl bg-amber-soft border border-clay/25 p-4 text-xs text-amber-ink text-left max-w-lg mx-auto">
            To protect your privacy, possible personal information
            @if (submission()!.redactedPiiTypes.length > 0) {
              ({{ submission()!.redactedPiiTypes.join(', ') }})
            }
            was automatically redacted before saving.
          </div>
        }

        <div class="flex flex-col sm:flex-row items-center justify-center gap-3 pt-4">
          <a
            routerLink="/wall"
            class="w-full sm:w-auto px-7 py-3 rounded-full bg-ink text-ivory text-sm hover:bg-clay transition-colors">
            Visit the Anonymous Wall
          </a>
          @if (submission()?.outcome === 'published') {
            <a
              [routerLink]="['/letters', submission()!.id]"
              class="w-full sm:w-auto px-7 py-3 rounded-full border border-stone bg-paper text-ink text-sm hover:bg-parchment transition-colors">
              View your letter
            </a>
          }
          <a
            routerLink="/write"
            class="w-full sm:w-auto px-7 py-3 rounded-full border border-linen text-ink-soft text-sm hover:bg-parchment transition-colors">
            Write another
          </a>
        </div>
      </div>

      @if (submission()?.supportRecommended) {
        <app-support-panel [supportType]="submission()!.supportType" />
      }
    </section>
  `
})
export class LetItGoComponent implements OnInit {
  private readonly lettersApi = inject(LettersApiService);
  readonly submission = signal<SubmitLetterResponse | null>(null);

  ngOnInit(): void {
    this.submission.set(this.lettersApi.getLastSubmission());
  }
}
