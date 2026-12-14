import { StoreEditor } from "@/components/admin/store-editor";
export default async function EditApp({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  return (
    <StoreEditor
      storeOrigin={process.env.APAZONE_STORE_ORIGIN ?? "http://127.0.0.1:3100"}
      id={(await params).id}
    />
  );
}
