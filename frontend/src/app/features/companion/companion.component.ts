import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SupportChatMessage, SupportType } from '../../core/models/hush.models';
import { SupportApiService } from '../../core/services/support-api.service';
import { SupportPanelComponent } from '../../shared/components/support-panel/support-panel.component';

@Component({
  selector: 'app-companion',
  standalone: true,
  imports: [FormsModule, RouterLink, SupportPanelComponent],
  template: `
    <section class="max-w-3xl mx-auto px-5 sm:px-8 pt-12 pb-20 space-y-6 animate-fade-up">
      <div class="flex flex-col sm:flex-row sm:items-end justify-between gap-4">
        <div class="space-y-2">
          <p class="text-xs uppercase tracking-[0.22em] text-muted">Quiet companion</p>
          <h1 class="font-serif text-4xl sm:text-5xl text-ink font-normal">
            Someone quiet to sit with.
          </h1>
          <p class="text-sm text-ink-soft leading-relaxed max-w-xl">
            A gentle, anonymous space to talk things through. Nothing here is saved or logged,
            and replies run locally on your machine.
          </p>
        </div>

        @if (messages().length > 0) {
          <button
            type="button"
            (click)="clearChat()"
            class="self-start sm:self-auto px-4 py-2 rounded-full border border-stone bg-paper text-xs text-ink-soft hover:border-clay hover:text-ink transition-colors cursor-pointer shrink-0">
            Clear &amp; forget
          </button>
        }
      </div>

      <div class="rounded-xl bg-parchment/75 border border-linen px-4 py-3 text-xs text-ink-soft leading-relaxed">
        <strong class="font-medium text-ink">Anonymous &amp; ephemeral:</strong>
        This chat lives only in your browser tab and disappears when you leave or clear it.
        HUSH Companion is not a therapist or medical service. Avoid sharing personal details.
      </div>

      <div class="paper-card rounded-2xl p-5 sm:p-7 space-y-5">
        @if (messages().length === 0) {
          <div class="py-8 text-center space-y-5">
            <p class="font-serif text-2xl text-ink-soft italic">
              What has been sitting heavy on your mind today?
            </p>
            <div class="flex flex-wrap justify-center gap-2">
              @for (starter of starters; track starter) {
                <button
                  type="button"
                  (click)="useStarter(starter)"
                  class="px-4 py-2 rounded-full text-xs border border-linen bg-ivory text-ink-soft hover:border-clay hover:text-ink transition-all cursor-pointer">
                  {{ starter }}
                </button>
              }
            </div>
          </div>
        } @else {
          <div class="space-y-4 max-h-[28rem] overflow-y-auto pr-1" role="log" aria-live="polite">
            @for (msg of messages(); track $index) {
              <div [class]="msg.role === 'user' ? 'flex justify-end' : 'flex justify-start'">
                <div
                  class="max-w-[85%] rounded-2xl px-4 py-3 text-sm leading-relaxed whitespace-pre-line"
                  [class]="msg.role === 'user'
                    ? 'bg-ink text-ivory rounded-br-sm'
                    : 'bg-parchment/80 text-ink border border-linen/80 rounded-bl-sm'">
                  {{ msg.content }}
                </div>
              </div>
            }

            @if (sending()) {
              <div class="flex justify-start">
                <div class="rounded-2xl rounded-bl-sm px-4 py-3 bg-parchment/60 border border-linen/70 text-xs text-muted italic">
                  Listening...
                </div>
              </div>
            }
          </div>
        }

        @if (piiNotice()) {
          <p class="text-xs text-amber-ink bg-amber-soft border border-clay/25 rounded-lg px-3.5 py-2">
            Possible personal information was redacted locally before processing.
          </p>
        }

        @if (error()) {
          <p class="text-xs text-clay bg-clay-soft border border-clay/30 rounded-lg px-3.5 py-2" role="alert">
            {{ error() }}
          </p>
        }

        <form (ngSubmit)="sendMessage()" class="border-t border-linen/70 pt-4 flex flex-col sm:flex-row gap-3">
          <label for="companion-input" class="sr-only">Write a message to HUSH Companion</label>
          <textarea
            id="companion-input"
            name="draft"
            rows="2"
            [maxlength]="maxChars"
            [(ngModel)]="draft"
            (keydown.enter)="onEnterKey($event)"
            placeholder="Write whatever comes up... (Enter to send, Shift+Enter for newline)"
            class="flex-1 rounded-xl bg-ivory/60 border border-linen px-4 py-2.5 text-sm text-ink placeholder:text-stone focus:outline-none focus:border-clay focus:bg-paper transition-all resize-none"></textarea>
          <button
            type="submit"
            [disabled]="sending() || !draft.trim()"
            class="self-end sm:self-stretch px-7 py-2.5 rounded-full bg-ink text-ivory text-sm hover:bg-clay disabled:opacity-45 disabled:cursor-not-allowed transition-colors cursor-pointer shrink-0">
            {{ sending() ? 'Sending...' : 'Send' }}
          </button>
        </form>

        <div class="flex items-center justify-between text-[11px] text-muted">
          <span>Prefer to write without a reply? <a routerLink="/write" class="underline underline-offset-2 hover:text-ink">Open the Writing Room</a></span>
          <span class="tabular-nums">{{ draft.length }} / {{ maxChars }}</span>
        </div>
      </div>

      @if (supportRecommended()) {
        <app-support-panel [supportType]="supportType()" />
      }
    </section>
  `
})
export class CompanionComponent {
  private readonly supportApi = inject(SupportApiService);

  readonly maxChars = 1000;
  readonly starters = [
    'I just need to vent for a minute.',
    "I'm feeling quietly overwhelmed.",
    'I feel lonely tonight.',
    'Help me slow down my thoughts.'
  ];

  draft = '';

  readonly messages = signal<SupportChatMessage[]>([]);
  readonly sending = signal<boolean>(false);
  readonly error = signal<string | null>(null);
  readonly piiNotice = signal<boolean>(false);
  readonly supportRecommended = signal<boolean>(false);
  readonly supportType = signal<SupportType>('emotional');

  useStarter(text: string): void {
    this.draft = text;
    this.sendMessage();
  }

  onEnterKey(event: Event): void {
    const kb = event as KeyboardEvent;
    if (!kb.shiftKey) {
      kb.preventDefault();
      this.sendMessage();
    }
  }

  clearChat(): void {
    this.messages.set([]);
    this.draft = '';
    this.error.set(null);
    this.piiNotice.set(false);
    this.supportRecommended.set(false);
    this.supportType.set('emotional');
  }

  sendMessage(): void {
    const text = this.draft.trim();
    if (!text || this.sending()) return;

    this.error.set(null);
    this.piiNotice.set(false);

    // Capture last 12 turns before appending current message
    const history = this.messages().slice(-12);
    this.messages.update((list) => [...list, { role: 'user', content: text }]);
    this.draft = '';
    this.sending.set(true);

    this.supportApi.sendChatMessage({ message: text, history }).subscribe({
      next: (res) => {
        this.sending.set(false);
        this.messages.update((list) => [...list, { role: 'assistant', content: res.reply }]);
        if (res.piiRedacted) {
          this.piiNotice.set(true);
        }
        if (res.supportRecommended) {
          this.supportRecommended.set(true);
          if (res.supportType === 'crisis_immediate' || this.supportType() !== 'crisis_immediate') {
            this.supportType.set(res.supportType === 'none' ? 'emotional' : res.supportType);
          }
        }
      },
      error: (err) => {
        this.sending.set(false);
        const detail = err?.error?.detail
          ?? (err?.status === 429
            ? 'Please pause for a moment before sending another message.'
            : 'Could not reach the local companion right now. You can still write a letter or check support resources below.');
        this.error.set(detail);
        this.supportRecommended.set(true);
        this.supportType.set('emotional');
      }
    });
  }
}
