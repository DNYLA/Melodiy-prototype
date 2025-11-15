export type ThemeId = 'current' | 'vibrant' | 'refined' | 'glass';

export interface ThemeColors {
  // Main colors
  primary: string;
  secondary: string;
  accent: string;

  // Text colors
  content: string;
  contentSecondary: string;
  inactive: string;

  // Background colors
  background: string;
  base: string;
  baseAccent: string;
  modal: string;

  // Player colors
  playerActive: string;
  playerInactive: string;

  // Card colors (optional for gradients/special effects)
  cardBackground?: string;
  cardBorder?: string;
  cardHover?: string;
}

export interface ThemeEffects {
  // Shadow/glow effects
  cardShadow?: string;
  cardHoverShadow?: string;

  // Blur effects (for glassmorphism)
  backdropBlur?: string;

  // Border effects
  borderStyle?: string;

  // Special CSS properties
  customProperties?: Record<string, string>;
}

export interface Theme {
  id: ThemeId;
  name: string;
  description: string;
  colors: ThemeColors;
  effects?: ThemeEffects;
}
