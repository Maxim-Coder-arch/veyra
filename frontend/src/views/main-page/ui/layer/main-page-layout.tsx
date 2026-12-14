import type { ReactChildrenLayout } from "@/shared/types/props.type";

export const MainPageLayout = ({ children }: ReactChildrenLayout) => {
    return (
        <div className={"min-h-screen flex flex-col bg-black"}>
            { children }
        </div>
    )
}