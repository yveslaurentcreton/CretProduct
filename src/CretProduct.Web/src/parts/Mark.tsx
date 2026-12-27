// The bracket of the family, around a barcode that reads as a P.
export function Mark() {
  return (
    <svg className="mark" viewBox="0 0 64 64" aria-hidden="true">
      <path className="bracket" d="M21 10H11v44h10" />
      <path className="bars" d="M29 6.5h8.5v51H29zM42 6.5h4v28.5h-4zM50.5 6.5H59V35h-8.5z" />
    </svg>
  );
}
