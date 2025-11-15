import { useTheme } from '../../theme/useTheme';
import { ThemeId } from '../../theme/types';
import { cn } from '../../utils';

export function ThemeToggle() {
  const { currentTheme, availableThemes, setTheme } = useTheme();

  const cycleTheme = () => {
    const currentIndex = availableThemes.findIndex((t) => t.id === currentTheme.id);
    const nextIndex = (currentIndex + 1) % availableThemes.length;
    setTheme(availableThemes[nextIndex].id as ThemeId);
  };

  return (
    <button
      onClick={cycleTheme}
      className={cn(
        'flex items-center gap-2 px-3 py-2 rounded-lg',
        'bg-base hover:bg-base-accent transition-all duration-200',
        'border border-base-accent hover:border-primary'
      )}
      title={`Current theme: ${currentTheme.name}. Click to switch.`}
    >
      {/* Color indicators */}
      <div className="flex gap-1">
        <div
          className="w-2.5 h-2.5 rounded-full"
          style={{ backgroundColor: currentTheme.colors.primary }}
        />
        <div
          className="w-2.5 h-2.5 rounded-full"
          style={{ backgroundColor: currentTheme.colors.secondary }}
        />
      </div>
      <span className="text-xs text-content-secondary hidden sm:inline">
        {currentTheme.name}
      </span>
    </button>
  );
}
