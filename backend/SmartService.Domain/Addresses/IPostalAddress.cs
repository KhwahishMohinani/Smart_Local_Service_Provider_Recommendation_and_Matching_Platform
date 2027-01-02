namespace SmartService.Domain.Addresses;

public interface IPostalAddress
{
    string Country { get; set; }

    string State { get; set; }

    string City { get; set; }

    string PinCode { get; set; }

    string Area { get; set; }

    string Road { get; set; }

    string Building { get; set; }

    string Landmark { get; set; }

    string Address { get; set; }
}
