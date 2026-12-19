# Campus signal
```mermaid
flowchart LR
  subgraph Blackboard
    prop_glow[/"_Glow : Float = 0.85 range(0,4)"/]
  end
  subgraph Fragment
    subgraph g_palette["1 · Lens color"]
      vc["Vertex Color"]
    end
    subgraph g_led["2 · Light output"]
      gain["Multiply"]
    end
  end
  subgraph MasterStack
    out_base(["Base Color"])
  end
  vc -->|"Out → A"| gain
  prop_glow -->|"→ B"| gain
  gain -->|"Out → "| out_base
```
