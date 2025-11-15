import { useTheme } from '../../theme/useTheme';
import { ThemeId } from '../../theme/types';
import { cn } from '../../utils';

export function ThemeSwitcher() {
  const { currentTheme, availableThemes, setTheme } = useTheme();

  return (
    <div className="flex flex-col gap-3 p-4 bg-base rounded-lg">
      <h3 className="text-sm font-semibold text-content">Theme</h3>
      <div className="grid grid-cols-2 gap-2">
        {availableThemes.map((theme) => (
          <button
            key={theme.id}
            onClick={() => setTheme(theme.id as ThemeId)}
            className={cn(
              'relative flex flex-col items-start p-3 rounded-lg border-2 transition-all duration-200',
              'hover:scale-105 hover:shadow-lg',
              currentTheme.id === theme.id
                ? 'border-primary bg-primary/10'
                : 'border-base-accent bg-base hover:border-primary/50'
            )}
          >
            <div className="flex items-center gap-2 mb-2">
              {/* Color preview */}
              <div className="flex gap-1">
                <div
                  className="w-3 h-3 rounded-full"
                  style={{ backgroundColor: theme.colors.primary }}
                />
                <div
                  className="w-3 h-3 rounded-full"
                  style={{ backgroundColor: theme.colors.secondary }}
                />
                <div
                  className="w-3 h-3 rounded-full"
                  style={{ backgroundColor: theme.colors.accent }}
                />
              </div>
              {currentTheme.id === theme.id && (
                <span className="text-xs text-primary">✓</span>
              )}
            </div>
            <div className="text-left">
              <p className="text-sm font-semibold text-content">{theme.name}</p>
              <p className="text-xs text-content-secondary mt-1">
                {theme.description}
              </p>
            </div>
          </button>
        ))}
      </div>
    </div>
  );
}
