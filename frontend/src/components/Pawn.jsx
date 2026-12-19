/** A board game pawn in the player's colour. Decorative: the name is always written next to it. */
export default function Pawn({ color, size = 36 }) {
  return (
    <svg className="pawn" width={size} height={size} viewBox="0 0 32 32" aria-hidden="true">
      <path
        d="M16 2.500a6 6 0 0 1 3.800 10.700c.6 4.800 2.800 8 5.700 12.300v3.500h-19v-3.500c2.900-4.300 5.100-7.500 5.700-12.300A6 6 0 0 1 16 2.500z"
        fill={color}
        stroke="#fff"
        strokeWidth="2"
        strokeLinejoin="round"
      />
    </svg>
  );
}
