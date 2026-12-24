export type LetterMood =
  | 'reflective'
  | 'heavy'
  | 'hopeful'
  | 'grateful'
  | 'anxious'
  | 'grieving'
  | 'lonely'
  | 'frustrated'
  | 'quietjoy'
  | 'unspoken';

export type ReactionKey =
  | 'i_hear_you'
  | 'sending_warmth'
  | 'you_are_not_alone'
  | 'this_resonates';

export type SupportType = 'none' | 'emotional' | 'mental_health' | 'crisis_immediate';

export interface MoodOption {
  value: LetterMood;
  label: string;
  hint: string;
}

export interface ThemeOption {
  value: string;
  label: string;
}

export interface ReactionOption {
  key: ReactionKey;
  label: string;
}

export const MOOD_OPTIONS: MoodOption[] = [
  { value: 'reflective', label: 'Reflective', hint: 'Quiet thoughts' },
  { value: 'heavy', label: 'Heavy', hint: 'Carrying weight' },
  { value: 'lonely', label: 'Lonely', hint: 'Feeling distant' },
  { value: 'grieving', label: 'Grieving', hint: 'Holding loss' },
  { value: 'anxious', label: 'Anxious', hint: 'Restless mind' },
  { value: 'frustrated', label: 'Frustrated', hint: 'Needing release' },
  { value: 'hopeful', label: 'Hopeful', hint: 'Small light' },
  { value: 'grateful', label: 'Grateful', hint: 'Appreciation' },
  { value: 'quietjoy', label: 'Quiet joy', hint: 'Soft warmth' },
  { value: 'unspoken', label: 'Unspoken', hint: 'Hard to name' }
];

export const THEME_OPTIONS: ThemeOption[] = [
  { value: 'all', label: 'All letters' },
  { value: 'grief', label: 'Grief' },
  { value: 'loneliness', label: 'Loneliness' },
  { value: 'heartbreak', label: 'Heartbreak' },
  { value: 'anxiety', label: 'Anxiety' },
  { value: 'frustration', label: 'Frustration' },
  { value: 'healing', label: 'Healing' },
  { value: 'hope', label: 'Hope' },
  { value: 'gratitude', label: 'Gratitude' },
  { value: 'quiet_joy', label: 'Quiet joy' },
  { value: 'unspoken', label: 'Unspoken' }
];

export const GENTLE_REACTIONS: ReactionOption[] = [
  { key: 'i_hear_you', label: 'I hear you.' },
  { key: 'sending_warmth', label: 'Sending warmth.' },
  { key: 'you_are_not_alone', label: "You're not alone." },
  { key: 'this_resonates', label: 'This resonates.' }
];

export interface SubmitLetterRequest {
  title: string | null;
  content: string;
  mood: LetterMood | null;
  theme: string | null;
}

export interface SubmitLetterResponse {
  id: string;
  outcome: 'published' | 'held' | 'rejected';
  message: string;
  piiRedacted: boolean;
  redactedPiiTypes: string[];
  supportRecommended: boolean;
  supportType: SupportType;
  publishedAtUtc: string | null;
  expiresAtUtc: string | null;
  deletionToken: string | null;
}

export interface LetterSummary {
  id: string;
  title: string | null;
  content: string;
  mood: string | null;
  theme: string | null;
  publishedAtUtc: string;
  expiresAtUtc: string;
  acknowledgedReactions: ReactionKey[];
  supportRecommended: boolean;
  supportType: SupportType;
}

export interface PagedLettersResponse {
  items: LetterSummary[];
  page: number;
  pageSize: number;
  hasMore: boolean;
  availableThemes: string[];
}

export interface AddReactionResponse {
  letterId: string;
  reactionType: ReactionKey;
  acknowledgmentMessage: string;
}

export interface CountryOption {
  code: string;
  name: string;
}

export interface HelplineResource {
  name: string;
  description: string;
  phone: string | null;
  tollFree: string | null;
  smsOrChat: string | null;
  website: string | null;
  availability: string;
  isEmergency: boolean;
}

export interface SupportCatalogueResponse {
  countryCode: string;
  countryName: string;
  isFallbackToGlobal: boolean;
  verificationNote: string;
  resources: HelplineResource[];
  availableCountries: CountryOption[];
}

export interface SupportChatMessage {
  role: 'user' | 'assistant';
  content: string;
}

export interface SupportChatRequest {
  message: string;
  history: SupportChatMessage[];
}

export interface SupportChatResponse {
  reply: string;
  supportRecommended: boolean;
  supportType: SupportType;
  piiRedacted: boolean;
  degraded: boolean;
}

export function formatThemeLabel(theme: string | null | undefined): string {
  if (!theme) return 'Unspoken';
  const match = THEME_OPTIONS.find((t) => t.value === theme.toLowerCase());
  if (match) return match.label;
  return theme.replace(/_/g, ' ').replace(/\b\w/g, (c) => c.toUpperCase());
}
