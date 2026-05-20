Template Method defines the overall structure of an algorithm in a base class, while deferring specific steps to subclasses (or in modern C#, to delegates or virtual methods). The base class calls abstract methods that subclasses implement.

Modern C# can express this more cleanly with delegates and higher-order functions instead of inheritance.