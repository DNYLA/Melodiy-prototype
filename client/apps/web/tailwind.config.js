/** @type {import('tailwindcss').Config} */

module.exports = {
  content: ['{src,pages,components,app}/**/*!(*.stories|*.spec).{ts,tsx,html}'],
  theme: {
    extend: {
      colors: {
        primary: 'var(--color-primary)',
        secondary: 'var(--color-secondary)',
        accent: 'var(--color-accent)',
        inactive: 'var(--color-inactive)',
        base: 'var(--color-base)',
        'base-accent': 'var(--color-base-accent)',
        content: 'var(--color-content)',
        'content-secondary': 'var(--color-content-secondary)',
        background: 'var(--color-background)',
        modal: 'var(--color-modal)',
        'player-active': 'var(--color-player-active)',
        'player-inactive': 'var(--color-player-inactive)',
        'card-bg': 'var(--color-card-background)',
        'card-border': 'var(--color-card-border)',
        'card-hover': 'var(--color-card-hover)',
      },
      animation: {
        fade: 'fadeIn .5s ease-in-out',
      },
      keyframes: {
        fadeIn: {
          from: { opacity: 0 },
          to: { opacity: 1 },
        },
      },
      backdropBlur: {
        glass: 'var(--backdrop-blur)',
      },
    },
  },
  plugins: [],
};
