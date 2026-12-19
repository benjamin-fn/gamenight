import { useEffect, useRef } from 'react';

/**
 * A modal built on the native <dialog> element, which already handles focus, the Escape key and hiding the
 * page behind it from screen readers.
 */
export default function Dialog({ title, onClose, children }) {
  const ref = useRef(null);

  useEffect(() => {
    const dialog = ref.current;
    dialog.showModal();
    return () => dialog.close();
  }, []);

  return (
    <dialog ref={ref} aria-labelledby="dialog-title" onCancel={(event) => { event.preventDefault(); onClose(); }}>
      <div className="dialog-head">
        <h2 id="dialog-title">{title}</h2>
        <button type="button" className="quiet" onClick={onClose}>Close</button>
      </div>
      {children}
    </dialog>
  );
}
