"use client";
import { AlertCircle, LoaderCircle, PackageOpen } from "lucide-react";
export function Loading() {
  return (
    <div className="feedback" role="status">
      <LoaderCircle className="spin" />
      <p>در حال دریافت اطلاعات…</p>
    </div>
  );
}
export function Failure({
  error,
  retry,
}: {
  error: Error;
  retry?: () => void;
}) {
  return (
    <div className="feedback error" role="alert">
      <AlertCircle />
      <p>{error.message}</p>
      {retry && (
        <button className="secondary" onClick={retry}>
          تلاش دوباره
        </button>
      )}
    </div>
  );
}
export function Empty({
  title,
  children,
}: {
  title: string;
  children?: React.ReactNode;
}) {
  return (
    <div className="feedback">
      <PackageOpen size={40} />
      <h2>{title}</h2>
      {children}
    </div>
  );
}
