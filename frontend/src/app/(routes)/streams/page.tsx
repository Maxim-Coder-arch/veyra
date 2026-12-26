import type { Metadata } from "next";

import { PageStub } from "@/shared/ui/page-stab";

export const metadata: Metadata = { 
    title: "Стримы", 
}

const ForYouRoute = () => { 
    return (
        <PageStub title="Стримы" />
    )
}

export default ForYouRoute;