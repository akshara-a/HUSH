import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { LandingComponent } from './features/landing/landing.component';
import { WritingRoomComponent } from './features/writing-room/writing-room.component';
import { SupportPanelComponent } from './shared/components/support-panel/support-panel.component';
import { CompanionComponent } from './features/companion/companion.component';

describe('HUSH frontend components', () => {
  it('renders the landing page heading and CTAs', async () => {
    await TestBed.configureTestingModule({
      imports: [LandingComponent],
      providers: [provideRouter([])]
    }).compileComponents();

    const fixture = TestBed.createComponent(LandingComponent);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('HUSH.');
    expect(text).toContain('Some things are easier to write than say.');
    expect(text).toContain('Write a Letter');
    expect(text).toContain('Read Anonymous Letters');
  });

  it('validates minimum length before opening confirmation dialog', async () => {
    await TestBed.configureTestingModule({
      imports: [WritingRoomComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    const fixture = TestBed.createComponent(WritingRoomComponent);
    const component = fixture.componentInstance;
    component.content = 'Too short';
    component.requestConfirmation();
    fixture.detectChanges();

    expect(component.showConfirm()).toBe(false);
    expect(component.validationError()).toContain('at least 10 characters');

    component.content = 'This is a quiet letter with enough words to pass validation.';
    component.requestConfirmation();
    expect(component.showConfirm()).toBe(true);
  });

  it('displays crisis headline when supportType is crisis_immediate', async () => {
    await TestBed.configureTestingModule({
      imports: [SupportPanelComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    const fixture = TestBed.createComponent(SupportPanelComponent);
    fixture.componentInstance.supportType = 'crisis_immediate';
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('immediate danger');
    expect(text).toContain('not a replacement for professional mental health care');
  });

  it('renders the anonymous companion with privacy note and starter prompts', async () => {
    await TestBed.configureTestingModule({
      imports: [CompanionComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    const fixture = TestBed.createComponent(CompanionComponent);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Anonymous & ephemeral');
    expect(text).toContain('not a therapist or medical service');
    expect(text).toContain('I feel lonely tonight.');
  });
});
