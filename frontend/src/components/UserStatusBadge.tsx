/**
 * Renders a user's active/inactive state as a labelled badge. The state is conveyed
 * by text (not colour alone) so it remains accessible.
 */
export function UserStatusBadge({ isActive }: { isActive: boolean }) {
  return (
    <span className={`user-badge user-badge--${isActive ? 'active' : 'inactive'}`}>
      {isActive ? 'Active' : 'Deactivated'}
    </span>
  );
}
