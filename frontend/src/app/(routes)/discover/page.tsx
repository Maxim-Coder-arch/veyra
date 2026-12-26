import type { Metadata } from "next";

import { PageStub } from "@/shared/ui/page-stab";

export const metadata: Metadata = { 
    title: "Открытия", 
}

const ForYouRoute = () => { 
    return (
        <PageStub title="Открытия" />
    )
}

export default ForYouRoute;