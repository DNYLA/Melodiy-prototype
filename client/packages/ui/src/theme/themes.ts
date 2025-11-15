import { Theme } from './types';

export const themes: Record<string, Theme> = {
  current: {
    id: 'current',
    name: 'Current Dark',
    description: 'Your existing dark theme with teal accents',
    colors: {
      primary: '#319795',
      secondary: '#4adad7',
      accent: '#111111',
      content: '#e0e0e0',
      contentSecondary: '#898989',
      inactive: '#a3a3a3',
      background: '#060606',
      base: '#222222',
      baseAccent: '#898989',
      modal: '#202020',
      playerActive: '#333842',
      playerInactive: '#202020',
    },
  },

  vibrant: {
    id: 'vibrant',
    name: 'Vibrant',
    description: 'Neon energy with gradients and glows',
    colors: {
      primary: '#8b5cf6', // Electric purple
      secondary: '#ec4899', // Hot pink
      accent: '#f97316', // Vibrant orange
      content: '#f3f4f6',
      contentSecondary: '#9ca3af',
      inactive: '#6b7280',
      background: '#0a0612', // Deep purple-black
      base: '#1a1625',
      baseAccent: '#2d2438',
      modal: '#1f1829',
      playerActive: '#2d1b3d',
      playerInactive: '#1a1625',
      cardBackground: 'linear-gradient(135deg, #1a1625 0%, #2d1b3d 100%)',
      cardBorder: 'linear-gradient(135deg, #8b5cf6 0%, #ec4899 100%)',
      cardHover: 'linear-gradient(135deg, #a78bfa 0%, #f472b6 100%)',
    },
    effects: {
      cardShadow: '0 4px 20px rgba(139, 92, 246, 0.15)',
      cardHoverShadow: '0 8px 30px rgba(236, 72, 153, 0.3), 0 0 40px rgba(139, 92, 246, 0.2)',
      borderStyle: '1px solid rgba(139, 92, 246, 0.3)',
      customProperties: {
        '--gradient-primary': 'linear-gradient(135deg, #8b5cf6 0%, #ec4899 100%)',
        '--gradient-secondary': 'linear-gradient(135deg, #06b6d4 0%, #3b82f6 100%)',
        '--glow-primary': '0 0 20px rgba(139, 92, 246, 0.5)',
        '--glow-secondary': '0 0 20px rgba(236, 72, 153, 0.5)',
      },
    },
  },

  refined: {
    id: 'refined',
    name: 'Refined',
    description: 'Apple Music inspired elegance',
    colors: {
      primary: '#ff3b30', // Rich red
      secondary: '#8e8e93', // Soft gray
      accent: '#1c1c1e', // Deep charcoal
      content: '#ffffff',
      contentSecondary: '#98989d',
      inactive: '#636366',
      background: '#000000', // True black
      base: '#1c1c1e',
      baseAccent: '#2c2c2e',
      modal: '#1c1c1e',
      playerActive: '#2c2c2e',
      playerInactive: '#1c1c1e',
      cardBackground: '#1c1c1e',
      cardBorder: '#2c2c2e',
      cardHover: '#2c2c2e',
    },
    effects: {
      cardShadow: '0 2px 12px rgba(0, 0, 0, 0.4)',
      cardHoverShadow: '0 4px 20px rgba(0, 0, 0, 0.6)',
      borderStyle: '1px solid rgba(255, 255, 255, 0.08)',
      customProperties: {
        '--spacing-card': '16px',
        '--border-radius-card': '12px',
      },
    },
  },

  glass: {
    id: 'glass',
    name: 'Glass',
    description: 'Frosted glassmorphism with depth',
    colors: {
      primary: '#22d3ee', // Bright cyan
      secondary: '#60a5fa', // Soft blue
      accent: '#0ea5e9', // Sky blue
      content: '#f0f9ff',
      contentSecondary: '#bae6fd',
      inactive: '#7dd3fc',
      background: '#0f172a', // Dark blue-gray
      base: 'rgba(30, 41, 59, 0.6)', // Semi-transparent
      baseAccent: 'rgba(51, 65, 85, 0.6)',
      modal: 'rgba(30, 41, 59, 0.8)',
      playerActive: 'rgba(51, 65, 85, 0.8)',
      playerInactive: 'rgba(30, 41, 59, 0.6)',
      cardBackground: 'rgba(30, 41, 59, 0.4)',
      cardBorder: 'rgba(34, 211, 238, 0.3)',
      cardHover: 'rgba(51, 65, 85, 0.6)',
    },
    effects: {
      cardShadow: '0 4px 16px rgba(0, 0, 0, 0.2)',
      cardHoverShadow: '0 8px 32px rgba(34, 211, 238, 0.2)',
      backdropBlur: 'blur(12px)',
      borderStyle: '1px solid rgba(255, 255, 255, 0.1)',
      customProperties: {
        '--glass-border': '1px solid rgba(255, 255, 255, 0.1)',
        '--glass-blur': 'blur(12px)',
        '--glass-shadow': '0 8px 32px 0 rgba(31, 38, 135, 0.2)',
      },
    },
  },
};

export const defaultTheme = themes.current;
