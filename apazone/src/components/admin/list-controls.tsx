"use client";
import { Search } from "lucide-react";
import { faNumber } from "@/lib/api";
export function AdminSearch({
  onSearch,
  children,
}: {
  onSearch: (value: string) => void;
  children?: React.ReactNode;
}) {
  return (
    <div className="table-toolbar">
      <form
        className="search"
        onSubmit={(e) => {
          e.preventDefault();
          onSearch(String(new FormData(e.currentTarget).get("search") ?? ""));
        }}
      >
        <Search size={18} />
        <input
          name="search"
          aria-label="جست‌وجو"
          placeholder="جست‌وجو…"
          maxLength={100}
        />
        <button className="text-button">جست‌وجو</button>
      </form>
      {children}
    </div>
  );
}
export function AdminPagination({
  page,
  size,
  total,
  onPage,
}: {
  page: number;
  size: number;
  total: number;
  onPage: (page: number) => void;
}) {
  return (
    <div className="pagination">
      <button
        className="secondary"
        type="button"
        disabled={page <= 1}
        onClick={() => onPage(page - 1)}
      >
        قبلی
      </button>
      <span>
        صفحه {faNumber(page)} · {faNumber(total)} رکورد
      </span>
      <button
        className="secondary"
        type="button"
        disabled={page * size >= total}
        onClick={() => onPage(page + 1)}
      >
        بعدی
      </button>
    </div>
  );
}
