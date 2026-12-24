import { Component, Input, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  CountryOption,
  SupportCatalogueResponse,
  SupportType
} from '../../../core/models/hush.models';
import { SupportApiService } from '../../../core/services/support-api.service';

@Component({
  selector: 'app-support-panel',
  standalone: true,
  imports: [FormsModule],
  template: `
    <section
      class="rounded-2xl border p-6 sm:p-8 transition-colors"
      [class]="isCrisis()
        ? 'bg-clay-soft border-clay/40'
        : 'bg-sage-soft/75 border-sage/25'"
      role="region"
      aria-label="Compassionate support resources">
      <div class="space-y-4">
        <div class="space-y-2">
          <p class="text-xs uppercase tracking-[0.16em]" [class]="isCrisis() ? 'text-clay' : 'text-sage'">
            {{ isCrisis() ? 'Immediate support matters' : 'You are not alone' }}
          </p>
          <h2 class="font-serif text-2xl sm:text-3xl text-ink leading-snug">
            @if (isCrisis()) {
              If you might be in immediate danger, please reach out to someone right now.
            } @else {
              We noticed that you might be going through something difficult. You don't have to figure everything out alone.
            }
          </h2>
          <p class="text-sm text-ink-soft leading-relaxed max-w-2xl">
            HUSH and its local AI safety checks are not a replacement for professional mental health care.
            We never contact anyone automatically or share your letters with third parties.
          </p>
        </div>

        <div class="flex flex-col sm:flex-row sm:items-center gap-3 pt-1">
          <label for="support-country" class="text-xs uppercase tracking-[0.14em] text-muted">
            Choose your country for local helplines
          </label>
          <select
            id="support-country"
            class="rounded-lg border border-stone bg-paper px-3 py-2 text-sm text-ink focus:outline-none focus:border-clay sm:w-64"
            [ngModel]="selectedCountry()"
            (ngModelChange)="onCountryChange($event)">
            <option value="">Select a country...</option>
            @for (country of countries(); track country.code) {
              <option [value]="country.code">{{ country.name }}</option>
            }
          </select>
        </div>

        @if (loading()) {
          <p class="text-sm text-muted italic py-2">Finding verified resources...</p>
        }

        @if (error()) {
          <p class="text-sm text-clay py-2">{{ error() }}</p>
        }

        @if (catalogue(); as data) {
          <div class="grid gap-3 pt-2 sm:grid-cols-2">
            @for (item of data.resources; track item.name) {
              <div
                class="rounded-xl border p-4 bg-paper/90 space-y-1.5"
                [class]="item.isEmergency ? 'border-clay/50' : 'border-linen'">
                <div class="flex items-start justify-between gap-2">
                  <h3 class="font-medium text-sm text-ink">{{ item.name }}</h3>
                  @if (item.isEmergency) {
                    <span class="text-[10px] uppercase tracking-[0.12em] px-2 py-0.5 rounded-full bg-clay-soft text-clay border border-clay/30 shrink-0">
                      Emergency
                    </span>
                  }
                </div>
                <p class="text-xs text-ink-soft leading-relaxed">{{ item.description }}</p>
                <div class="pt-1 flex flex-wrap items-center gap-x-4 gap-y-1 text-sm text-ink">
                  @if (item.phone) {
                    <a
                      [href]="'tel:' + item.phone.replace(/\s+/g, '')"
                      class="font-medium underline underline-offset-4 decoration-stone hover:decoration-clay">
                      {{ item.phone }}
                    </a>
                  }
                  @if (item.tollFree && item.tollFree !== item.phone) {
                    <a
                      [href]="'tel:' + item.tollFree.replace(/\s+/g, '')"
                      class="text-xs text-ink-soft underline underline-offset-4 decoration-stone hover:decoration-clay">
                      Toll-free: {{ item.tollFree }}
                    </a>
                  }
                  @if (item.website) {
                    <a
                      [href]="item.website"
                      target="_blank"
                      rel="noopener noreferrer"
                      class="text-xs text-sage underline underline-offset-4 hover:text-ink">
                      Visit website
                    </a>
                  }
                </div>
                @if (item.smsOrChat) {
                  <p class="text-xs text-muted">{{ item.smsOrChat }}</p>
                }
                <p class="text-[11px] text-muted">{{ item.availability }}</p>
              </div>
            }
          </div>

          <p class="text-[11px] text-muted leading-relaxed pt-1">
            {{ data.verificationNote }}
          </p>
        }

        <div class="border-t border-stone/40 pt-4 text-xs text-ink-soft leading-relaxed space-y-1">
          <p>
            <strong class="font-medium text-ink">Other gentle options:</strong>
            Consider sending a quiet message to a friend, family member, or trusted person you feel safe with,
            or speaking with a qualified doctor, counsellor, or therapist.
          </p>
        </div>
      </div>
    </section>
  `
})
export class SupportPanelComponent implements OnInit {
  private readonly supportApi = inject(SupportApiService);

  @Input() supportType: SupportType = 'mental_health';

  readonly countries = signal<CountryOption[]>([
    { code: 'IN', name: 'India' },
    { code: 'US', name: 'United States' },
    { code: 'GB', name: 'United Kingdom' },
    { code: 'CA', name: 'Canada' },
    { code: 'AU', name: 'Australia' },
    { code: 'GLOBAL', name: 'Other / International' }
  ]);
  readonly selectedCountry = signal<string>('');
  readonly catalogue = signal<SupportCatalogueResponse | null>(null);
  readonly loading = signal<boolean>(false);
  readonly error = signal<string | null>(null);

  isCrisis(): boolean {
    return this.supportType === 'crisis_immediate';
  }

  ngOnInit(): void {
    this.supportApi.getCountries().subscribe({
      next: (list) => {
        if (list.length > 0) {
          this.countries.set(list);
        }
      },
      error: () => {
        // Fallback country list already populated
      }
    });
  }

  onCountryChange(code: string): void {
    this.selectedCountry.set(code);
    this.error.set(null);

    if (!code) {
      this.catalogue.set(null);
      return;
    }

    this.loading.set(true);
    this.supportApi.getResources(code).subscribe({
      next: (response) => {
        this.catalogue.set(response);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load local helplines right now. For immediate danger, call your local emergency number (e.g. 112 in India, 911 in the US/Canada, 999 in the UK).');
        this.loading.set(false);
      }
    });
  }
}
