import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import { Theme, ThemeId } from './types';
import { themes, defaultTheme } from './themes';

interface ThemeStore {
  currentTheme: Theme;
  setTheme: (themeId: ThemeId) => void;
  availableThemes: Theme[];
}

export const useTheme = create<ThemeStore>()(
  persist(
    (set) => ({
      currentTheme: defaultTheme,
      availableThemes: Object.values(themes),
      setTheme: (themeId: ThemeId) => {
        const theme = themes[themeId];
        if (theme) {
          set({ currentTheme: theme });
          applyThemeToDocument(theme);
        }
      },
    }),
    {
      name: 'melodiy-theme',
      onRehydrateStorage: () => (state) => {
        // Apply theme on initial load
        if (state?.currentTheme) {
          applyThemeToDocument(state.currentTheme);
        }
      },
    }
  )
);

// Apply theme CSS variables to document
function applyThemeToDocument(theme: Theme) {
  const root = document.documentElement;

  // Apply color variables
  Object.entries(theme.colors).forEach(([key, value]) => {
    const cssVarName = `--color-${key.replace(/([A-Z])/g, '-$1').toLowerCase()}`;
    root.style.setProperty(cssVarName, value);
  });

  // Apply custom properties from effects
  if (theme.effects?.customProperties) {
    Object.entries(theme.effects.customProperties).forEach(([key, value]) => {
      root.style.setProperty(key, value);
    });
  }

  // Apply backdrop blur if supported
  if (theme.effects?.backdropBlur) {
    root.style.setProperty('--backdrop-blur', theme.effects.backdropBlur);
  }

  // Apply data attribute for theme-specific styles
  root.setAttribute('data-theme', theme.id);
}

// Initialize theme on module load
if (typeof window !== 'undefined') {
  const initialState = useTheme.getState();
  applyThemeToDocument(initialState.currentTheme);
}
