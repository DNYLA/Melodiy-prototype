import { ThemeSwitcher } from '@melodiy/ui/components/ThemeSwitcher';
import { useTheme } from '@melodiy/ui';
import { Button } from '@melodiy/ui/inputs';
import { CollectionCard, CollectionCardSize } from '@melodiy/ui/cards';

export default function DesignPreview() {
  const { currentTheme } = useTheme();

  const sampleArtists = [
    { id: '1', name: 'Sample Artist', imageSrc: '' },
  ];

  return (
    <main className="flex flex-col w-full p-8 gap-y-8">
      {/* Header */}
      <div className="flex flex-col gap-2">
        <h1 className="text-4xl font-bold text-content">
          V3 Design System Preview
        </h1>
        <p className="text-content-secondary">
          Current Theme: <span className="text-primary font-semibold">{currentTheme.name}</span>
        </p>
        <p className="text-sm text-content-secondary max-w-2xl">
          {currentTheme.description}
        </p>
      </div>

      {/* Theme Switcher */}
      <section>
        <ThemeSwitcher />
      </section>

      {/* Color Palette */}
      <section className="flex flex-col gap-4">
        <h2 className="text-2xl font-semibold text-content">Color Palette</h2>
        <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-5 gap-4">
          <ColorSwatch
            name="Primary"
            color={currentTheme.colors.primary}
            description="Main brand color"
          />
          <ColorSwatch
            name="Secondary"
            color={currentTheme.colors.secondary}
            description="Accent color"
          />
          <ColorSwatch
            name="Accent"
            color={currentTheme.colors.accent}
            description="UI elements"
          />
          <ColorSwatch
            name="Background"
            color={currentTheme.colors.background}
            description="Page background"
          />
          <ColorSwatch
            name="Base"
            color={currentTheme.colors.base}
            description="Card background"
          />
          <ColorSwatch
            name="Content"
            color={currentTheme.colors.content}
            description="Primary text"
          />
          <ColorSwatch
            name="Content Secondary"
            color={currentTheme.colors.contentSecondary}
            description="Secondary text"
          />
          <ColorSwatch
            name="Inactive"
            color={currentTheme.colors.inactive}
            description="Disabled state"
          />
          <ColorSwatch
            name="Modal"
            color={currentTheme.colors.modal}
            description="Modal background"
          />
          <ColorSwatch
            name="Player Active"
            color={currentTheme.colors.playerActive}
            description="Playing state"
          />
        </div>
      </section>

      {/* Typography */}
      <section className="flex flex-col gap-4">
        <h2 className="text-2xl font-semibold text-content">Typography</h2>
        <div className="flex flex-col gap-3 p-6 bg-base rounded-lg">
          <h1 className="text-4xl font-bold text-content">Heading 1</h1>
          <h2 className="text-3xl font-semibold text-content">Heading 2</h2>
          <h3 className="text-2xl font-medium text-content">Heading 3</h3>
          <p className="text-base text-content">Body text - Regular</p>
          <p className="text-sm text-content-secondary">Small text - Secondary</p>
          <p className="text-xs text-inactive">Extra small text - Inactive</p>
        </div>
      </section>

      {/* Buttons */}
      <section className="flex flex-col gap-4">
        <h2 className="text-2xl font-semibold text-content">Buttons</h2>
        <div className="flex flex-wrap gap-4 p-6 bg-base rounded-lg">
          <Button variant="default" size="default">
            Default Button
          </Button>
          <Button variant="alternative" size="default">
            Alternative Button
          </Button>
          <Button variant="unstyled" size="default">
            Unstyled Button
          </Button>
          <Button variant="default" size="lg">
            Large Button
          </Button>
        </div>
      </section>

      {/* Cards */}
      <section className="flex flex-col gap-4">
        <h2 className="text-2xl font-semibold text-content">Cards</h2>
        <div className="grid grid-cols-2 md:grid-cols-4 lg:grid-cols-6 gap-6 p-6 bg-base rounded-lg">
          <CollectionCard
            id="1"
            title="Sample Album"
            artists={sampleArtists}
            size={CollectionCardSize.Medium}
          />
          <CollectionCard
            id="2"
            title="Another Album"
            artists={sampleArtists}
            size={CollectionCardSize.Medium}
          />
          <CollectionCard
            id="3"
            title="Third Album"
            artists={sampleArtists}
            size={CollectionCardSize.Medium}
          />
          <CollectionCard
            id="4"
            title="Fourth Album"
            artists={sampleArtists}
            size={CollectionCardSize.Medium}
          />
        </div>
      </section>

      {/* Panel Examples */}
      <section className="flex flex-col gap-4">
        <h2 className="text-2xl font-semibold text-content">Panels & Containers</h2>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div className="p-6 bg-base rounded-lg border border-base-accent">
            <h3 className="text-lg font-semibold text-content mb-2">Base Panel</h3>
            <p className="text-sm text-content-secondary">
              This is a standard panel using the base background color with subtle border.
            </p>
          </div>
          <div className="p-6 bg-modal rounded-lg">
            <h3 className="text-lg font-semibold text-content mb-2">Modal Panel</h3>
            <p className="text-sm text-content-secondary">
              This panel uses the modal background color, typically for overlays.
            </p>
          </div>
          {currentTheme.id === 'glass' && (
            <div className="p-6 glass-effect rounded-lg">
              <h3 className="text-lg font-semibold text-content mb-2">Glass Effect</h3>
              <p className="text-sm text-content-secondary">
                This panel demonstrates the glassmorphism effect with backdrop blur.
              </p>
            </div>
          )}
          {currentTheme.id === 'vibrant' && (
            <div className="p-6 gradient-border rounded-lg">
              <h3 className="text-lg font-semibold text-content mb-2">Gradient Border</h3>
              <p className="text-sm text-content-secondary">
                This panel showcases the gradient border effect.
              </p>
            </div>
          )}
        </div>
      </section>

      {/* Player Mock */}
      <section className="flex flex-col gap-4">
        <h2 className="text-2xl font-semibold text-content">Player States</h2>
        <div className="flex flex-col gap-4">
          <div className="p-5 bg-player-active rounded-xl">
            <p className="text-content">Player - Active State</p>
            <p className="text-xs text-content-secondary mt-1">
              This is how the player looks when music is playing
            </p>
          </div>
          <div className="p-5 bg-player-inactive rounded-xl">
            <p className="text-content">Player - Inactive State</p>
            <p className="text-xs text-content-secondary mt-1">
              This is how the player looks when paused or stopped
            </p>
          </div>
        </div>
      </section>

      {/* Theme Effects */}
      {currentTheme.effects && (
        <section className="flex flex-col gap-4">
          <h2 className="text-2xl font-semibold text-content">Theme Effects</h2>
          <div className="p-6 bg-base rounded-lg">
            <dl className="grid grid-cols-1 md:grid-cols-2 gap-4">
              {currentTheme.effects.cardShadow && (
                <>
                  <dt className="text-sm font-semibold text-content">Card Shadow:</dt>
                  <dd className="text-sm text-content-secondary font-mono">
                    {currentTheme.effects.cardShadow}
                  </dd>
                </>
              )}
              {currentTheme.effects.backdropBlur && (
                <>
                  <dt className="text-sm font-semibold text-content">Backdrop Blur:</dt>
                  <dd className="text-sm text-content-secondary font-mono">
                    {currentTheme.effects.backdropBlur}
                  </dd>
                </>
              )}
              {currentTheme.effects.borderStyle && (
                <>
                  <dt className="text-sm font-semibold text-content">Border Style:</dt>
                  <dd className="text-sm text-content-secondary font-mono">
                    {currentTheme.effects.borderStyle}
                  </dd>
                </>
              )}
            </dl>
          </div>
        </section>
      )}
    </main>
  );
}

// Color swatch component
function ColorSwatch({
  name,
  color,
  description,
}: {
  name: string;
  color: string;
  description: string;
}) {
  return (
    <div className="flex flex-col gap-2 p-3 bg-base rounded-lg border border-base-accent">
      <div
        className="w-full h-16 rounded-md"
        style={{ backgroundColor: color }}
      />
      <div>
        <p className="text-sm font-semibold text-content">{name}</p>
        <p className="text-xs text-content-secondary">{description}</p>
        <p className="text-xs text-inactive font-mono mt-1">{color}</p>
      </div>
    </div>
  );
}
