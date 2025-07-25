namespace ImageServiceLibrary.Interfaces; 
internal interface ICommand {
    void Executte();
    void Undo();
}
