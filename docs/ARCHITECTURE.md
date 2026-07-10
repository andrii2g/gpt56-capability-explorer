# Architecture

WP-000 establishes the project boundaries. `Core` owns abstractions and domain
records. Infrastructure projects reference `Core`; `Cli` composes everything.
