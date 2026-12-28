/** A placeholder mark made for this sample: a crate with an A cut into it. */
export function Logo() {
  return (
    <svg className="logo" viewBox="0 0 232 64" role="img" aria-label="Acme">
      <rect width="64" height="64" fill="var(--signal)" />
      <path d="M32 10 54 54H42l-4-9H26l-4 9H10Zm0 19-3 8h6Z" fill="var(--ink)" fillRule="evenodd" />
      <text x="76" y="52" textLength="152" lengthAdjust="spacingAndGlyphs">
        ACME
      </text>
    </svg>
  );
}
