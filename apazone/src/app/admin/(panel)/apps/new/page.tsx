import { StoreEditor } from "@/components/admin/store-editor";
export default function NewApp() {
  return (
    <StoreEditor
      storeOrigin={process.env.APAZONE_STORE_ORIGIN ?? "http://127.0.0.1:3100"}
    />
  );
}
